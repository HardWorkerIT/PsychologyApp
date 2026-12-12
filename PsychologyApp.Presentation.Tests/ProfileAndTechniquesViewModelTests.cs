using System.Collections.Specialized;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using PsychologyApp.Application.Abstractions.Startup;
using PsychologyApp.Application.Abstractions.Integration;
using PsychologyApp.Application.ClinicalCare;
using PsychologyApp.Application.Configuration;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.Practice;
using PsychologyApp.Application.Quot;
using PsychologyApp.Application.Technique;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Domain.Practice;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Entities.Profile;
using PsychologyApp.Presentation.Shared.Navigation;
using PsychologyApp.Presentation.Shared.Services.Dialogs;
using PsychologyApp.Presentation.Shared.Services.Notifications;
using PsychologyApp.Presentation.Shared.Services.Preferences;
using PsychologyApp.Presentation.Features.RunTechniqueSession;
using PsychologyApp.Presentation.Features.ManageProfile;
using PsychologyApp.Presentation.Features.ManageProfile.Index;
using PsychologyApp.Presentation.Features.ManageQuotes;
using PsychologyApp.Presentation.Features.RunTests;
using PsychologyApp.Presentation.Shared.Services.Clipboard;
using PsychologyApp.Presentation.Shared.Services.Toasts;
using PsychologyApp.Presentation.Pages.RunTechniqueSession.Techniques;
using PsychologyApp.Presentation.Pages.ManageProfile.ProfileUser;
using PsychologyApp.Presentation.Features.ManageQuotes.Index;
using Xunit;

namespace PsychologyApp.Presentation.Tests;

[Collection("Localization")]
public sealed class UserViewModelTests
{
    public UserViewModelTests()
    {
        AppStrings.LanguageOverride = UserPreferences.DefaultLanguage;
    }

    [Fact]
    public async Task Constructor_BuildsFeaturedTechniquesFromOnboardingConcern()
    {
        Mock<IUserProgressService> progress = new();
        Mock<IQuotService> quotService = new();
        Mock<INavigationService> navigation = new();
        Mock<IUserPreferencesStore> preferences = new();
        preferences.Setup(p => p.Load()).Returns(new UserPreferencesState { OnboardingConcern = OnboardingConcernKeys.Body });

        UserViewModel viewModel = new(
            NullLogger<UserViewModel>.Instance,
            Options.Create(new AppSettings()),
            navigation.Object,
            new QuotesChangeNotifier(),
            new ProfileStatsLoader(progress.Object),
            new ProfileQuotesLoader(quotService.Object, new ProfileQuotesPresenter()),
            new ProfilePracticeHistoryLoader(progress.Object, new PracticeHistoryFormatter(Mock.Of<ITechniqueCatalogService>())),
            new ProfileFeaturedTechniquesBuilder(
                preferences.Object,
                TechniqueCatalogTestHelper.CreateGateway(),
                TechniqueCatalogTestHelper.CreateRecommendationService()),
            TopViewModelTestHelpers.CreateQuoteCommandsFactory(quotService.Object),
            new ProfileScreenCoordinator(new UserProfileRefreshCoordinator()),
            TopViewModelTestHelpers.CreateLanguageReloader(quotService.Object, preferences.Object),
            preferences.Object);

        TaskCompletionSource<bool> initialized = new(TaskCreationOptions.RunContinuationsAsynchronously);
        NotifyCollectionChangedEventHandler onTechniquesChanged = (_, _) =>
        {
            if (viewModel.Techniques.Count == 4)
            {
                initialized.TrySetResult(true);
            }
        };
        viewModel.Techniques.CollectionChanged += onTechniquesChanged;
        if (viewModel.Techniques.Count != 4)
        {
            await initialized.Task.WaitAsync(TimeSpan.FromSeconds(5));
        }

        viewModel.Techniques.CollectionChanged -= onTechniquesChanged;

        Assert.Equal(4, viewModel.Techniques.Count);
        Assert.Equal("0", viewModel.TechniquesCompletedCount);
    }

    [Fact]
    public async Task RefreshAsync_SkipsQuotesWhenAlreadyLoaded()
    {
        Mock<IUserProgressService> progress = new();
        progress.Setup(p => p.CountTechniqueCompletionsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(0L);
        progress.Setup(p => p.CountTestResultsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(0L);
        progress.Setup(p => p.GetStreakDaysAsync(It.IsAny<CancellationToken>())).ReturnsAsync(0);
        progress.Setup(p => p.GetLastTechniqueCompletionDateAsync(It.IsAny<CancellationToken>())).ReturnsAsync((DateTime?)null);
        progress.Setup(p => p.GetRecentSessionResultsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        Mock<IQuotService> quotService = new();
        quotService.Setup(q => q.GetFavouritesAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new QuotDTO { QuotId = 1, Text = "Quote", Title = "Author", IsFavourite = true }]);

        Mock<INavigationService> navigation = new();
        Mock<IUserPreferencesStore> preferences = new();
        preferences.Setup(p => p.Load()).Returns(new UserPreferencesState { OnboardingConcern = OnboardingConcernKeys.Body });

        ProfileQuotesLoader quotesLoader = new(quotService.Object, new ProfileQuotesPresenter());
        UserViewModel viewModel = new(
            NullLogger<UserViewModel>.Instance,
            Options.Create(new AppSettings()),
            navigation.Object,
            new QuotesChangeNotifier(),
            new ProfileStatsLoader(progress.Object),
            quotesLoader,
            new ProfilePracticeHistoryLoader(progress.Object, new PracticeHistoryFormatter(Mock.Of<ITechniqueCatalogService>())),
            new ProfileFeaturedTechniquesBuilder(
                preferences.Object,
                TechniqueCatalogTestHelper.CreateGateway(),
                TechniqueCatalogTestHelper.CreateRecommendationService()),
            TopViewModelTestHelpers.CreateQuoteCommandsFactory(quotService.Object),
            new ProfileScreenCoordinator(new UserProfileRefreshCoordinator()),
            TopViewModelTestHelpers.CreateLanguageReloader(quotService.Object, preferences.Object),
            preferences.Object);

        await viewModel.InitAsync();
        await ViewModels.VmTestHelpers.WaitUntilAsync(() => quotesLoader.LoadedOnce);

        quotService.Verify(q => q.GetFavouritesAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.True(quotesLoader.LoadedOnce);
        Assert.Single(viewModel.Quotes);

        await viewModel.RefreshAsync(forceQuotesReload: false);
        await Task.Delay(100);

        quotService.Verify(q => q.GetFavouritesAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);

        await viewModel.RefreshAsync(forceQuotesReload: true);
        await Task.Delay(100);

        quotService.Verify(q => q.GetFavouritesAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.AtLeast(2));
    }
}

[Collection("Localization")]
public sealed class TechniquesViewModelTests
{
    public TechniquesViewModelTests()
    {
        AppStrings.LanguageOverride = UserPreferences.DefaultLanguage;
    }

    [Fact]
    public async Task FailedDatabaseStartupEndsPracticeLoadingAndShowsTheErrorState()
    {
        DatabaseReadySignal databaseReady = new();
        _ = databaseReady.SignalFailureAndWaitForRetryAsync(new InvalidOperationException("database unavailable"));
        IUserProgressService progress = Mock.Of<IUserProgressService>();
        IUserPreferencesStore preferences = new InMemoryUserPreferencesStore();
        TechniquesViewModel viewModel = CreateViewModel(
            Mock.Of<ITechniqueService>(), Mock.Of<INavigationService>(), CreateDashboardLoader(progress, preferences),
            progress, preferences: preferences, databaseReady: databaseReady);

        await viewModel.EnsureInitializedAsync();

        Assert.True(viewModel.IsFail);
        Assert.False(viewModel.IsLoadingOverlayVisible);
        Assert.False(viewModel.HasInitialized);
    }

    [Theory]
    [InlineData(NavigationRunStatus.Completed, false)]
    [InlineData(NavigationRunStatus.DroppedTimeout, true)]
    [InlineData(NavigationRunStatus.DroppedInactiveSource, true)]
    public async Task TryOpenPendingTechniqueAsync_RestoresRequestsThatDidNotOpen(NavigationRunStatus status, bool restore)
    {
        Mock<IUserProgressService> progress = new();
        progress.Setup(p => p.GetStreakDaysAsync(It.IsAny<CancellationToken>())).ReturnsAsync(0);
        progress.Setup(p => p.GetLastTechniqueCompletionDateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((DateTime?)null);
        progress.Setup(p => p.GetRecentMoodsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        progress.Setup(p => p.GetRecentSessionResultsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        progress.Setup(p => p.GetLastPracticeDatesAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, DateTime>(StringComparer.Ordinal));
        progress.Setup(p => p.GetSessionDraftKeysAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<string>(StringComparer.Ordinal));
        progress.Setup(p => p.GetMostRecentTestResultAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TestResultDTO?)null);

        Mock<IUserPreferencesStore> preferences = new();
        preferences.Setup(p => p.Load()).Returns(new UserPreferencesState { OnboardingConcern = OnboardingConcernKeys.Body });
        preferences.Setup(p => p.ConsumePendingTechnique()).Returns(TechniqueId.Spin);

        Mock<INavigationService> navigation = new();
        navigation.Setup(n => n.OpenReminderTechniqueAsync(TechniqueId.Spin)).ReturnsAsync(status);

        Mock<ITechniqueService> techniqueService = new();
        techniqueService.Setup(s => s.GetTechniquesPageAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        PracticeDashboardLoader dashboardLoader = CreateDashboardLoader(progress.Object, preferences.Object);
        TechniquesViewModel viewModel = CreateViewModel(
            techniqueService.Object,
            navigation.Object,
            dashboardLoader,
            progress.Object,
            preferences: preferences.Object);

        await viewModel.TryOpenPendingTechniqueAsync();

        navigation.Verify(n => n.OpenReminderTechniqueAsync(TechniqueId.Spin), Times.Once);
        preferences.Verify(p => p.RestorePendingTechnique(TechniqueId.Spin), restore ? Times.Once() : Times.Never());
    }

    [Theory]
    [InlineData(NavigationRunStatus.Completed, false)]
    [InlineData(NavigationRunStatus.DroppedTimeout, true)]
    [InlineData(NavigationRunStatus.DroppedInactiveSource, true)]
    [InlineData(NavigationRunStatus.Failed, true)]
    public async Task TryOpenPendingJournalAsync_RetainsRequestsThatDidNotOpen(NavigationRunStatus status, bool pending)
    {
        InMemoryUserPreferencesStore preferences = new();
        preferences.SetPendingOpenJournal();
        Mock<IUserProgressService> progress = new();
        Mock<INavigationService> navigation = new();
        navigation.Setup(n => n.OpenReminderJournalAsync()).ReturnsAsync(status);
        TechniquesViewModel viewModel = CreateViewModel(
            Mock.Of<ITechniqueService>(), navigation.Object, CreateDashboardLoader(progress.Object, preferences),
            progress.Object, preferences: preferences);

        await viewModel.TryOpenPendingJournalAsync();

        navigation.Verify(n => n.OpenReminderJournalAsync(), Times.Once);
        Assert.Equal(pending, preferences.ConsumePendingOpenJournal());
    }

    [Fact]
    public async Task RefreshOnAppear_DoesNotReloadCustomTechniquesPage()
    {
        Mock<IUserProgressService> progress = new();
        progress.Setup(p => p.GetRecentMoodsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        progress.Setup(p => p.GetRecentPracticeIntensityAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        progress.Setup(p => p.GetStreakDaysAsync(It.IsAny<CancellationToken>())).ReturnsAsync(2);
        progress.Setup(p => p.GetLastTechniqueCompletionDateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(DateTime.UtcNow);
        progress.Setup(p => p.GetMostRecentTestResultAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TestResultDTO?)null);
        progress
            .Setup(p => p.GetLastPracticeDatesAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, DateTime>(StringComparer.Ordinal));
        progress
            .Setup(p => p.GetSessionDraftKeysAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<string>(StringComparer.Ordinal));
        progress.Setup(p => p.GetSessionDraftAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        Mock<IUserPreferencesStore> preferences = new();
        preferences.Setup(p => p.Load()).Returns(new UserPreferencesState());

        Mock<INavigationService> navigation = new();
        Mock<ITechniqueService> techniqueService = new();
        techniqueService.Setup(s => s.GetTechniquesPageAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        PracticeDashboardLoader dashboardLoader = CreateDashboardLoader(progress.Object, preferences.Object);
        TechniquesViewModel viewModel = CreateViewModel(
            techniqueService.Object,
            navigation.Object,
            dashboardLoader,
            progress.Object);

        await viewModel.EnsureInitializedAsync();
        techniqueService.Invocations.Clear();

        await viewModel.RefreshOnAppearAsync();

        techniqueService.Verify(
            s => s.GetTechniquesPageAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
        Assert.Equal(2, viewModel.StreakDays);
    }

    [Fact]
    public async Task TechniqueMessage_AppliesSurgicalAdd()
    {
        Action<TechniqueMessage>? messageHandler = null;
        Mock<ITechniqueMessenger> messenger = new();
        messenger.Setup(m => m.Subscribe(It.IsAny<object>(), It.IsAny<Action<TechniqueMessage>>()))
            .Callback<object, Action<TechniqueMessage>>((_, handler) => messageHandler = handler);

        Mock<IUserProgressService> progress = new();
        progress.Setup(p => p.GetRecentMoodsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        progress.Setup(p => p.GetRecentPracticeIntensityAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        progress.Setup(p => p.GetStreakDaysAsync(It.IsAny<CancellationToken>())).ReturnsAsync(0);
        progress.Setup(p => p.GetLastTechniqueCompletionDateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((DateTime?)null);
        progress.Setup(p => p.GetMostRecentTestResultAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TestResultDTO?)null);
        progress
            .Setup(p => p.GetLastPracticeDatesAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, DateTime>(StringComparer.Ordinal));
        progress
            .Setup(p => p.GetSessionDraftKeysAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<string>(StringComparer.Ordinal));
        progress.Setup(p => p.GetSessionDraftAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        Mock<IUserPreferencesStore> preferences = new();
        preferences.Setup(p => p.Load()).Returns(new UserPreferencesState());

        Mock<INavigationService> navigation = new();
        Mock<ITechniqueService> techniqueService = new();
        techniqueService.Setup(s => s.GetTechniquesPageAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        PracticeDashboardLoader dashboardLoader = CreateDashboardLoader(progress.Object, preferences.Object);
        TechniquesViewModel viewModel = CreateViewModel(
            techniqueService.Object,
            navigation.Object,
            dashboardLoader,
            progress.Object,
            messenger.Object);

        await viewModel.EnsureInitializedAsync();
        Assert.NotNull(messageHandler);

        techniqueService.Invocations.Clear();

        messageHandler!(new TechniqueMessage
        {
            MessageType = TechniqueMessageType.Add,
            Technique = new TechniqueDTO
            {
                TechniqueId = 42,
                Header = "Custom",
                Description = "Desc",
                Subject = "Theme",
                Author = "Author",
                Date = "Today"
            }
        });
        await Task.Delay(500);

        techniqueService.Verify(
            s => s.GetTechniquesPageAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
        Assert.True(viewModel.IsTechniquesGrouped);
        Assert.Contains(viewModel.TechniqueGroups.SelectMany(g => g), item => item.Id == 42);
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 2)]
    public async Task OnlyTheBackButtonReturnsFromFinderResultsToTheSituationPicker(bool usedBackButton, int situationPickerOpenCount)
    {
        var dialogs = new Mock<IDialogService>();
        dialogs.SetupSequence(d => d.PickOptionStepAsync(AppStrings.PracticeFinderTitle, It.IsAny<IReadOnlyList<DialogOptionItem>>(), AppStrings.Cancel))
            .ReturnsAsync(new DialogSelection<string>("practice-need:Quick", false))
            .ReturnsAsync(new DialogSelection<string>(null, false));
        dialogs.Setup(d => d.PickOptionStepAsync(AppStrings.PracticeFinderResultsTitle, It.IsAny<IReadOnlyList<DialogOptionItem>>(), AppStrings.Back))
            .ReturnsAsync(new DialogSelection<string>(null, usedBackButton));
        var progress = new Mock<IUserProgressService>();
        progress.Setup(service => service.GetSavedNextStepsAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var viewModel = CreateViewModel(Mock.Of<ITechniqueService>(), Mock.Of<INavigationService>(),
            CreateDashboardLoader(progress.Object, new InMemoryUserPreferencesStore()), progress.Object, dialogs: dialogs.Object);

        await ViewModels.VmTestHelpers.RunAsync(viewModel.FindPracticeCommand);

        dialogs.Verify(d => d.PickOptionStepAsync(AppStrings.PracticeFinderResultsTitle, It.IsAny<IReadOnlyList<DialogOptionItem>>(), AppStrings.Back), Times.Once);
        dialogs.Verify(d => d.PickOptionStepAsync(AppStrings.PracticeFinderTitle, It.IsAny<IReadOnlyList<DialogOptionItem>>(), AppStrings.Cancel),
            Times.Exactly(situationPickerOpenCount));
    }

    private static PracticeDashboardLoader CreateDashboardLoader(
        IUserProgressService progress,
        IUserPreferencesStore preferences) =>
        new(
            progress,
            preferences,
            TechniqueCatalogTestHelper.CreateTodayRecommendationResolver(),
            Mock.Of<IClinicalCareService>());

    private static TechniquesViewModel CreateViewModel(
        ITechniqueService techniqueService,
        INavigationService navigationService,
        PracticeDashboardLoader dashboardLoader,
        IUserProgressService userProgressService,
        ITechniqueMessenger? techniqueMessenger = null,
        IUserPreferencesStore? preferences = null,
        IDatabaseReadySignal? databaseReady = null,
        IDialogService? dialogs = null)
    {
        return new TechniquesViewModel(
            techniqueService,
            Mock.Of<IToastService>(),
            dialogs ?? Mock.Of<IDialogService>(),
            techniqueMessenger ?? Mock.Of<ITechniqueMessenger>(),
            navigationService,
            new TechniqueListBuilder(userProgressService, TechniqueCatalogTestHelper.CreateGateway()),
            databaseReady ?? TestDatabaseReady.CreateSignaled(),
            dashboardLoader,
            TechniqueCatalogTestHelper.CreateTodayRecommendationResolver(),
            new TechniquesListInitializer(),
            new PracticeClinicalDashboardEnricher(
                Mock.Of<IClinicalCareService>(),
                Mock.Of<Microsoft.Extensions.Logging.ILogger<PracticeClinicalDashboardEnricher>>()),
            Mock.Of<IClinicalCareService>(),
            Options.Create(new AppSettings()),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<TechniquesViewModel>>(),
            preferences ?? new InMemoryUserPreferencesStore());
    }
}

file static class TopViewModelTestHelpers
{
    public static QuoteItemCommandsFactory CreateQuoteCommandsFactory(IQuotService quotService) =>
        new(
            quotService,
            new QuotesChangeNotifier(),
            Mock.Of<IAppClipboardService>(),
            Mock.Of<IToastService>(),
            Options.Create(new AppSettings()),
            Mock.Of<IShareSheet>(),
            NullLogger<QuoteItemCommandsFactory>.Instance);

    public static LanguageContentReloader CreateLanguageReloader(IQuotService quotService, IUserPreferencesStore preferences)
    {
        Mock<IAppStartupService> startup = new();
        startup.Setup(service => service.RefreshQuoteFeedAsync(It.IsAny<Func<string>>(), It.IsAny<CancellationToken>()))
            .Returns((Func<string> _, CancellationToken token) => quotService.ReseedFeedAsync(QuoteCatalogPolicy.DefaultFeedSeedCount, token));
        return new(
            quotService,
            new CachedQuotContentProvider(Mock.Of<IQuotContentProvider>()),
            new CachedTestCatalogProvider(
                Mock.Of<ITestCatalogProvider>()),
            new CachedTechniqueCatalogProvider(Mock.Of<ITechniqueCatalogProvider>()),
            Mock.Of<ITechniqueCatalogService>(),
            preferences, startup.Object);
    }
}
