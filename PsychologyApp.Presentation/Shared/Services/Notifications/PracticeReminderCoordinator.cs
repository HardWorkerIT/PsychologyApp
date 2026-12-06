using PsychologyApp.Application.Models.Practice;
using PsychologyApp.Application.Practice;
using PsychologyApp.Application.Recommendations;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Domain.Notifications;
using PsychologyApp.Domain.Practice;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Services.Preferences;

namespace PsychologyApp.Presentation.Shared.Services.Notifications;

public sealed class PracticeReminderCoordinator(
    IUserProgressService progress,
    IUserPreferencesStore preferencesStore,
    ITechniqueRecommendationService recommendationService,
    ITechniqueCatalogService techniqueCatalog,
    IPracticeReminderScheduler scheduler,
    TimeProvider? timeProvider = null) : IPracticeReminderCoordinator
{
    private const int ReadFailureRetryHours = 6;
    private readonly SemaphoreSlim _syncGate = new(1, 1);
    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;

    public Task SyncAsync(CancellationToken cancellationToken = default) => SyncAsync(askPermission: true, cancellationToken);

    public Task RescheduleAsync(CancellationToken cancellationToken = default) => SyncAsync(askPermission: false, cancellationToken);

    private async Task SyncAsync(bool askPermission, CancellationToken cancellationToken)
    {
        bool permissionGranted = true;
        UserPreferencesState initialState = preferencesStore.Load();
        if (askPermission && PracticeReminderPolicy.ShouldSchedule(initialState.PracticeRemindersEnabled, initialState.HasCompletedOnboarding))
        {
            permissionGranted = await scheduler.RequestPermissionIfNeededAsync(cancellationToken);
        }

        await _syncGate.WaitAsync(cancellationToken);
        try
        {
            await SyncCoreAsync(permissionGranted, cancellationToken);
        }
        finally
        {
            _syncGate.Release();
        }
    }

    private async Task SyncCoreAsync(bool permissionGranted, CancellationToken cancellationToken)
    {
        UserPreferencesState state = preferencesStore.Load();

        if (!PracticeReminderPolicy.ShouldSchedule(state.PracticeRemindersEnabled, state.HasCompletedOnboarding))
        {
            scheduler.Cancel();
            return;
        }

        if (!permissionGranted)
        {
            scheduler.Cancel();
            return;
        }

        (bool historyRead, DateTime? lastPracticeUtc) = await TryGetLastPracticeUtcAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        state = preferencesStore.Load();
        if (!PracticeReminderPolicy.ShouldSchedule(state.PracticeRemindersEnabled, state.HasCompletedOnboarding))
        {
            scheduler.Cancel();
            return;
        }

        if (!historyRead)
        {
            scheduler.ScheduleRetry(TimeZoneInfo.ConvertTime(_time.GetUtcNow().AddHours(ReadFailureRetryHours), _time.LocalTimeZone).DateTime);
            return;
        }

        (TechniqueId techniqueId, string title, string body) = await ResolveReminderContentAsync(
            state.OnboardingConcern, cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();
        state = preferencesStore.Load();
        DateTime? nextFireLocal = PracticeReminderPolicy.ResolveNextFireLocal(
            state.PracticeRemindersEnabled, state.HasCompletedOnboarding, lastPracticeUtc,
            state.PracticeReminderHour, _time.GetLocalNow().DateTime, _time.LocalTimeZone);
        if (nextFireLocal is null)
        {
            scheduler.Cancel();
            return;
        }
        scheduler.Schedule(nextFireLocal.Value, techniqueId, title, body);
    }

    private async Task<(bool Succeeded, DateTime? LastPracticeUtc)> TryGetLastPracticeUtcAsync(CancellationToken cancellationToken)
    {
        try
        {
            DateTime? lastPracticeUtc = await progress.GetLastTechniqueCompletionDateAsync(cancellationToken);
            return (true, lastPracticeUtc);
        }
        catch (Exception readError) when (readError is not OperationCanceledException)
        {
            BestEffort.Report(readError);
            return (false, null);
        }
    }

    private async Task<(TechniqueId TechniqueId, string Title, string Body)> ResolveReminderContentAsync(
        string onboardingConcern,
        CancellationToken cancellationToken)
    {
        try
        {
            TodayRecommendationContext context =
                await TodayRecommendationContextBuilder.BuildAsync(progress, onboardingConcern, cancellationToken, _time);
            TodayRecommendationDecision decision = recommendationService.ResolveTodayTechnique(context);
            TechniqueId techniqueId = decision.TechniqueId;
            BuiltInTechniqueDefinition definition = await techniqueCatalog.GetAsync(techniqueId, cancellationToken);
            return (
                techniqueId,
                AppStrings.PracticeReminderTitleNamed(definition.ListTitle),
                AppStrings.PracticeReminderBodyNamed(definition.ListTitle, string.Empty));
        }
        catch (Exception readError) when (readError is not OperationCanceledException)
        {
            BestEffort.Report(readError);
            return (TechniqueId.Grounding, AppStrings.PracticeReminderTitle, AppStrings.PracticeReminderBody);
        }
    }
}
