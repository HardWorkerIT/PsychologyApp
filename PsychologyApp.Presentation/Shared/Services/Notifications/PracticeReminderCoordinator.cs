using PsychologyApp.Application.Models.Practice;
using PsychologyApp.Application.Practice;
using PsychologyApp.Application.Recommendations;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Domain.Notifications;
using PsychologyApp.Domain.Practice;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Lib.Recommendations;
using PsychologyApp.Presentation.Shared.Services.Preferences;

namespace PsychologyApp.Presentation.Shared.Services.Notifications;

public sealed class PracticeReminderCoordinator(
    IUserProgressService progress,
    IUserPreferencesStore preferencesStore,
    ITechniqueRecommendationService recommendationService,
    ITechniqueCatalogService techniqueCatalog,
    ITodayRecommendationReasonFormatter reasonFormatter,
    IPracticeReminderScheduler scheduler) : IPracticeReminderCoordinator
{
    public Task SyncAsync(CancellationToken cancellationToken = default) => SyncAsync(askPermission: true, cancellationToken);

    public Task RescheduleAsync(CancellationToken cancellationToken = default) => SyncAsync(askPermission: false, cancellationToken);

    private async Task SyncAsync(bool askPermission, CancellationToken cancellationToken)
    {
        UserPreferencesState state = preferencesStore.Load();

        if (!PracticeReminderPolicy.ShouldSchedule(state.PracticeRemindersEnabled, state.HasCompletedOnboarding))
        {
            scheduler.Cancel();
            return;
        }

        if (askPermission && !await scheduler.RequestPermissionIfNeededAsync(cancellationToken))
        {
            scheduler.Cancel();
            return;
        }

        DateTime? lastPracticeUtc = await TryGetLastPracticeUtcAsync(cancellationToken);
        _ = reasonFormatter;
        (TechniqueId techniqueId, string title, string body) = await ResolveReminderContentAsync(
            state.OnboardingConcern, cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();
        state = preferencesStore.Load();
        DateTime? nextFireLocal = PracticeReminderPolicy.ResolveNextFireLocal(
            state.PracticeRemindersEnabled, state.HasCompletedOnboarding, lastPracticeUtc,
            state.PracticeReminderHour, DateTime.Now);
        if (nextFireLocal is null)
        {
            scheduler.Cancel();
            return;
        }
        scheduler.Schedule(nextFireLocal.Value, techniqueId, title, body);
    }

    // Reschedule can run from a background receiver before the app window opens; a database failure falls back to a generic reminder.
    private async Task<DateTime?> TryGetLastPracticeUtcAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await progress.GetLastTechniqueCompletionDateAsync(cancellationToken);
        }
        catch (Exception readError) when (readError is not OperationCanceledException)
        {
            BestEffort.Report(readError);
            return null;
        }
    }

    private async Task<(TechniqueId TechniqueId, string Title, string Body)> ResolveReminderContentAsync(
        string onboardingConcern,
        CancellationToken cancellationToken)
    {
        try
        {
            TodayRecommendationContext context =
                await TodayRecommendationContextBuilder.BuildAsync(progress, onboardingConcern, cancellationToken);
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
