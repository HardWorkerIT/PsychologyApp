using PsychologyApp.Application.Models;
using PsychologyApp.Application.Quot;
using PsychologyApp.Domain.Notifications;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Services.Preferences;

namespace PsychologyApp.Presentation.Shared.Services.Notifications;

public sealed class QuoteReminderCoordinator(
    IUserPreferencesStore preferencesStore,
    IQuoteReminderScheduler scheduler,
    IQuotService quotService) : IQuoteReminderCoordinator
{
    private readonly SemaphoreSlim _syncGate = new(1, 1);

    public Task SyncAsync(CancellationToken cancellationToken = default) => SyncAsync(askPermission: true, cancellationToken);

    public Task RescheduleAsync(CancellationToken cancellationToken = default) => SyncAsync(askPermission: false, cancellationToken);

    private async Task SyncAsync(bool askPermission, CancellationToken cancellationToken)
    {
        bool permissionGranted = true;
        UserPreferencesState initialState = preferencesStore.Load();
        if (askPermission && QuoteReminderPolicy.ShouldSchedule(initialState.QuoteRemindersEnabled, initialState.HasCompletedOnboarding))
        {
            permissionGranted = await scheduler.RequestPermissionIfNeededAsync(cancellationToken);
        }

        await _syncGate.WaitAsync(cancellationToken);
        try
        {
            UserPreferencesState state = preferencesStore.Load();
            if (!QuoteReminderPolicy.ShouldSchedule(state.QuoteRemindersEnabled, state.HasCompletedOnboarding))
            {
                scheduler.Cancel();
                return;
            }

            if (!permissionGranted)
            {
                scheduler.Cancel();
                return;
            }

            await SyncScheduledAsync(cancellationToken);
        }
        finally
        {
            _syncGate.Release();
        }
    }

    private async Task SyncScheduledAsync(CancellationToken cancellationToken)
    {
        string body = AppStrings.QuoteReminderBody;
        try
        {
            QuotDTO? daily =
                await quotService.GetDailyQuoteAsync(DateOnly.FromDateTime(DateTime.Today), cancellationToken);
            if (daily is { Text: { Length: > 0 } text })
            {
                body = AppStrings.QuoteReminderBodySnippet(text);
            }
        }
        catch (Exception bestEffortError) when (bestEffortError is not OperationCanceledException)
        {
            // Keep generic body if catalog lookup fails.
            BestEffort.Report(bestEffortError);
        }

        cancellationToken.ThrowIfCancellationRequested();
        UserPreferencesState state = preferencesStore.Load();
        DateTime? nextFireLocal = QuoteReminderPolicy.ResolveNextFireLocal(
            state.QuoteRemindersEnabled, state.HasCompletedOnboarding, state.QuoteReminderHour, DateTime.Now);
        if (nextFireLocal is null)
        {
            scheduler.Cancel();
            return;
        }
        scheduler.Schedule(
            nextFireLocal.Value,
            AppStrings.QuoteReminderTitle,
            body);
    }
}
