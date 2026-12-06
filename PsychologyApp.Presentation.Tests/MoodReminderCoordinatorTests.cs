using Moq;
using PsychologyApp.Application.Abstractions.Persistence;
using PsychologyApp.Application.Chat;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.Quot;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Domain.Practice;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Services.Notifications;
using Xunit;

namespace PsychologyApp.Presentation.Tests;

public sealed class MoodReminderCoordinatorTests
{
    private sealed class FixedClock(DateTimeOffset utc, TimeZoneInfo zone) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utc;
        public override TimeZoneInfo LocalTimeZone => zone;
    }

    [Fact]
    public async Task MoodReminder_UsesTheProvidersTimeZoneForTheRecentCheckIn()
    {
        var store = new InMemoryUserPreferencesStore();
        store.Save(new UserPreferencesState { HasCompletedOnboarding = true, MoodRemindersEnabled = true, MoodReminderHour = 20 });
        var progress = new Mock<IUserProgressService>();
        progress.Setup(p => p.GetMoodsAsync(It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new MoodEntryDTO { MoodLevel = 3, RecordedAt = new DateTime(2026, 12, 6, 5, 0, 0, DateTimeKind.Utc) }]);
        TimeZoneInfo zone = TimeZoneInfo.CreateCustomTimeZone("Test UTC+14", TimeSpan.FromHours(14), "Test UTC+14", "Test UTC+14");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 6, 5, 30, 0, TimeSpan.Zero), zone);
        var scheduler = new RecordingMoodReminderScheduler();

        await new MoodReminderCoordinator(progress.Object, store, scheduler, clock).RescheduleAsync();

        Assert.Equal(new DateTime(2026, 12, 7, 20, 0, 0), scheduler.LastFireAt);
    }

    [Fact]
    public async Task QuoteReminder_UsesTheQuoteFromTheDeliveryDay()
    {
        var store = new InMemoryUserPreferencesStore();
        store.Save(new UserPreferencesState { HasCompletedOnboarding = true, QuoteRemindersEnabled = true, QuoteReminderHour = 20 });
        var quotes = new Mock<IQuotService>();
        quotes.Setup(q => q.GetDailyQuoteTextAsync(new DateOnly(2026, 12, 7), It.IsAny<CancellationToken>()))
            .ReturnsAsync("Tomorrow's quote");
        var scheduler = new Mock<IQuoteReminderScheduler>();
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 6, 21, 0, 0, TimeSpan.Zero), TimeZoneInfo.Utc);

        await new QuoteReminderCoordinator(store, scheduler.Object, quotes.Object, clock).RescheduleAsync();

        scheduler.Verify(s => s.Schedule(new DateTime(2026, 12, 7, 20, 0, 0), It.IsAny<string>(),
            AppStrings.QuoteReminderBodySnippet("Tomorrow's quote")), Times.Once);
        quotes.Verify(q => q.GetDailyQuoteAsync(It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DisablingMoodRemindersWhileHistoryLoadsPreventsScheduling()
    {
        var store = new InMemoryUserPreferencesStore();
        UserPreferencesState enabled = new() { HasCompletedOnboarding = true, MoodRemindersEnabled = true, MoodReminderHour = 20 };
        store.Save(enabled);
        var history = new TaskCompletionSource<IReadOnlyList<MoodEntryDTO>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var progress = new Mock<IUserProgressService>();
        progress.Setup(service => service.GetMoodsAsync(It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<int>(),
            It.IsAny<CancellationToken>())).Returns(history.Task);
        var scheduler = new RecordingMoodReminderScheduler();
        var coordinator = new MoodReminderCoordinator(progress.Object, store, scheduler);

        Task reschedule = coordinator.RescheduleAsync();
        store.Save(enabled with { MoodRemindersEnabled = false });
        Task disable = coordinator.RescheduleAsync();
        history.SetResult([]);
        await Task.WhenAll(reschedule, disable).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.True(scheduler.WasCancelled);
        Assert.False(scheduler.WasScheduled);
    }

    [Fact]
    public async Task RenamingAnInactiveChatDoesNotPostponeItsReminder()
    {
        var store = new InMemoryUserPreferencesStore();
        store.Save(new UserPreferencesState
        {
            HasCompletedOnboarding = true, Language = "ru", ChatRemindersEnabled = true, ChatReminderHour = 20
        });
        var repository = new Mock<IChatRepository>();
        repository.Setup(repo => repo.GetSessionsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(
            [new ChatSessionDTO { UpdatedAt = DateTime.UtcNow, LastMessageAt = DateTime.UtcNow.AddDays(-7) }]);
        var scheduler = new Mock<IChatReminderScheduler>();
        DateTime tomorrow = DateTime.Today.AddDays(1).AddHours(20);

        await new ChatReminderCoordinator(repository.Object, store, scheduler.Object).RescheduleAsync();

        scheduler.Verify(s => s.Schedule(tomorrow, It.IsAny<string>(), It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task ChatReminder_RescheduleAsync_RequestsSilentRetryWhenRepositoryFails()
    {
        var store = new InMemoryUserPreferencesStore();
        store.Save(new UserPreferencesState
        {
            HasCompletedOnboarding = true, Language = "ru", ChatRemindersEnabled = true, ChatReminderHour = 20
        });
        var repository = new Mock<IChatRepository>();
        repository.Setup(repo => repo.GetSessionsAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("simulated db error"));
        var scheduler = new Mock<IChatReminderScheduler>();

        await new ChatReminderCoordinator(repository.Object, store, scheduler.Object).RescheduleAsync();

        scheduler.Verify(s => s.Schedule(It.IsAny<DateTime>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        scheduler.Verify(s => s.Cancel(), Times.Never);
        scheduler.Verify(s => s.ScheduleRetry(It.IsAny<DateTime>()), Times.Once);
    }

    [Fact]
    public async Task PracticeReminder_RescheduleAsync_RequestsSilentRetryWhenDatabaseFails()
    {
        var store = new InMemoryUserPreferencesStore();
        store.Save(new UserPreferencesState
        {
            HasCompletedOnboarding = true, Language = "ru", PracticeRemindersEnabled = true, PracticeReminderHour = 20
        });
        var progress = new Mock<IUserProgressService>();
        progress.Setup(p => p.GetLastTechniqueCompletionDateAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("simulated db error"));
        var recommendations = new Mock<PsychologyApp.Application.Recommendations.ITechniqueRecommendationService>();
        var catalog = new Mock<PsychologyApp.Application.Practice.ITechniqueCatalogService>();
        var scheduler = new Mock<IPracticeReminderScheduler>();

        var coordinator = new PracticeReminderCoordinator(
            progress.Object, store, recommendations.Object, catalog.Object, scheduler.Object);

        await coordinator.RescheduleAsync();

        scheduler.Verify(s => s.Schedule(It.IsAny<DateTime>(), It.IsAny<TechniqueId>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        scheduler.Verify(s => s.Cancel(), Times.Never);
        scheduler.Verify(s => s.ScheduleRetry(It.IsAny<DateTime>()), Times.Once);
    }

    [Fact]
    public async Task SyncAsync_SchedulesWhenEnabledAndOnboarded()
    {
        var store = new InMemoryUserPreferencesStore();
        store.Save(new UserPreferencesState
        {
            HasCompletedOnboarding = true,
            MoodRemindersEnabled = true,
            MoodReminderHour = 20
        });

        var scheduler = new RecordingMoodReminderScheduler();
        var coordinator = new MoodReminderCoordinator(new Mock<IUserProgressService>().Object, store, scheduler);

        await coordinator.SyncAsync();

        Assert.True(scheduler.WasScheduled);
        Assert.False(scheduler.WasCancelled);
        Assert.Equal(AppStrings.MoodReminderTitle, scheduler.LastTitle);
        Assert.Equal(AppStrings.MoodReminderBody, scheduler.LastBody);
    }

    [Fact]
    public async Task SyncAsync_AutomaticHourFollowsUsualCheckIns()
    {
        var store = new InMemoryUserPreferencesStore();
        store.Save(new UserPreferencesState
        {
            HasCompletedOnboarding = true,
            MoodRemindersEnabled = true,
            MoodReminderHour = UserPreferences.MoodReminderAutoHour
        });
        // Five past evenings at 21:xx local time, none today, so today's reminder is not covered.
        MoodEntryDTO[] moods = [.. Enumerable.Range(1, 5).Select(daysAgo => new MoodEntryDTO
        {
            MoodLevel = 3,
            RecordedAt = DateTime.Today.AddDays(-daysAgo).AddHours(21.25).ToUniversalTime()
        })];
        Mock<IUserProgressService> progress = new();
        progress
            .Setup(service => service.GetMoodsAsync(It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(moods);
        var scheduler = new RecordingMoodReminderScheduler();

        await new MoodReminderCoordinator(progress.Object, store, scheduler).SyncAsync();

        Assert.Equal(21, scheduler.LastFireAt?.Hour);
    }

    [Fact]
    public async Task SyncAsync_CancelsWhenDisabled()
    {
        var store = new InMemoryUserPreferencesStore();
        store.Save(new UserPreferencesState
        {
            HasCompletedOnboarding = true,
            MoodRemindersEnabled = false
        });

        var scheduler = new RecordingMoodReminderScheduler();
        var coordinator = new MoodReminderCoordinator(new Mock<IUserProgressService>().Object, store, scheduler);

        await coordinator.SyncAsync();

        Assert.True(scheduler.WasCancelled);
        Assert.False(scheduler.WasScheduled);
    }

    [Fact]
    public async Task SyncAsync_CancelsWhenNotificationPermissionIsDenied()
    {
        var store = new InMemoryUserPreferencesStore();
        store.Save(new UserPreferencesState
        {
            HasCompletedOnboarding = true,
            MoodRemindersEnabled = true,
            MoodReminderHour = 20
        });

        var scheduler = new RecordingMoodReminderScheduler(permissionGranted: false);
        var coordinator = new MoodReminderCoordinator(new Mock<IUserProgressService>().Object, store, scheduler);

        await coordinator.SyncAsync();

        Assert.True(scheduler.WasCancelled);
        Assert.False(scheduler.WasScheduled);
    }

    [Fact]
    public async Task RescheduleAsync_DoesNotRequestPermissionOrCancelReminder()
    {
        var store = new InMemoryUserPreferencesStore();
        store.Save(new UserPreferencesState
        {
            HasCompletedOnboarding = true,
            MoodRemindersEnabled = true,
            MoodReminderHour = 20
        });

        var scheduler = new RecordingMoodReminderScheduler(permissionGranted: false);
        var coordinator = new MoodReminderCoordinator(new Mock<IUserProgressService>().Object, store, scheduler);

        await coordinator.RescheduleAsync();

        Assert.False(scheduler.WasPermissionRequested);
        Assert.True(scheduler.WasScheduled);
        Assert.False(scheduler.WasCancelled);
    }

    [Fact]
    public void SettingsPresenter_BuildState_PersistsMoodReminderFields()
    {
        var presenter = new PsychologyApp.Presentation.Features.ManageProfile.SettingsPreferencesPresenter();
        UserPreferencesState saved = new()
        {
            HasCompletedOnboarding = true,
            MoodRemindersEnabled = false,
            MoodReminderHour = 9
        };

        UserPreferencesState built = presenter.BuildState(
            UserPreferences.DefaultLanguage,
            UserPreferences.DefaultTheme,
            UserPreferences.DefaultForm,
            UserPreferences.DefaultSize,
            isBold: false,
            questionnaireAutoAdvance: true,
            practiceRemindersEnabled: true,
            practiceReminderHour: UserPreferences.DefaultPracticeReminderHour,
            quoteRemindersEnabled: false,
            quoteReminderHour: UserPreferences.DefaultQuoteReminderHour,
            moodRemindersEnabled: true,
            moodReminderHour: 20,
            chatRemindersEnabled: false,
            chatReminderHour: UserPreferences.DefaultChatReminderHour,
            onboardingConcern: OnboardingConcernKeys.Anxiety,
            saved);

        Assert.True(built.MoodRemindersEnabled);
        Assert.Equal(20, built.MoodReminderHour);
    }

    private sealed class RecordingMoodReminderScheduler(bool permissionGranted = true) : IMoodReminderScheduler
    {
        public bool IsSupported => true;
        public bool WasScheduled { get; private set; }
        public bool WasCancelled { get; private set; }
        public bool WasPermissionRequested { get; private set; }
        public string? LastTitle { get; private set; }
        public string? LastBody { get; private set; }
        public DateTime? LastFireAt { get; private set; }

        public Task<bool> RequestPermissionIfNeededAsync(CancellationToken cancellationToken = default)
        {
            WasPermissionRequested = true;
            return Task.FromResult(permissionGranted);
        }

        public void Schedule(DateTime fireAtLocal, string title, string body)
        {
            WasScheduled = true;
            LastFireAt = fireAtLocal;
            LastTitle = title;
            LastBody = body;
        }

        public void Cancel() => WasCancelled = true;
    }
}
