using PsychologyApp.Application.Models;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Domain.Notifications;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Shared.Services.Preferences;

namespace PsychologyApp.Presentation.Shared.Services.Notifications;

public sealed class MoodReminderCoordinator(
    IUserProgressService progress,
    IUserPreferencesStore preferencesStore,
    IMoodReminderScheduler scheduler,
    TimeProvider? timeProvider = null) : IMoodReminderCoordinator
{
    private readonly SemaphoreSlim _syncGate = new(1, 1);
    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;

    public Task SyncAsync(CancellationToken cancellationToken = default) => SyncAsync(askPermission: true, cancellationToken);

    public Task RescheduleAsync(CancellationToken cancellationToken = default) => SyncAsync(askPermission: false, cancellationToken);

    private async Task SyncAsync(bool askPermission, CancellationToken cancellationToken)
    {
        bool permissionGranted = true;
        UserPreferencesState initialState = preferencesStore.Load();
        if (askPermission && QuoteReminderPolicy.ShouldSchedule(initialState.MoodRemindersEnabled, initialState.HasCompletedOnboarding))
        {
            permissionGranted = await scheduler.RequestPermissionIfNeededAsync(cancellationToken);
        }

        await _syncGate.WaitAsync(cancellationToken);
        try
        {
            UserPreferencesState state = preferencesStore.Load();
            if (!QuoteReminderPolicy.ShouldSchedule(state.MoodRemindersEnabled, state.HasCompletedOnboarding))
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
        List<DateTime> checkInsLocal = await LoadCheckInsLocalAsync(cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();
        UserPreferencesState state = preferencesStore.Load();
        if (!QuoteReminderPolicy.ShouldSchedule(state.MoodRemindersEnabled, state.HasCompletedOnboarding))
        {
            scheduler.Cancel();
            return;
        }

        int hour = UserPreferences.NormalizeMoodReminderHour(state.MoodReminderHour) == UserPreferences.MoodReminderAutoHour
            ? MoodReminderPolicy.UsualHour(checkInsLocal) ?? UserPreferences.MoodReminderFallbackHour
            : state.MoodReminderHour;

        scheduler.Schedule(
            MoodReminderPolicy.NextFireLocal(hour, checkInsLocal, _time.GetLocalNow().DateTime),
            AppStrings.MoodReminderTitle,
            AppStrings.MoodReminderBody);
    }

    // The sync also runs from the alarm receiver, where the app may be started without its window. If the check-ins cannot be
    // read there, the reminder still gets its next alarm (at the fallback hour) instead of stopping until the app is opened.
    private async Task<List<DateTime>> LoadCheckInsLocalAsync(CancellationToken cancellationToken)
    {
        try
        {
            DateTime nowUtc = _time.GetUtcNow().UtcDateTime;
            IReadOnlyList<MoodEntryDTO> moods = await progress.GetMoodsAsync(
                nowUtc - MoodReminderPolicy.HistoryWindow, nowUtc, 500, cancellationToken);
            TimeZoneInfo zone = _time.LocalTimeZone;
            return [.. moods.Select(mood => TimeZoneInfo.ConvertTimeFromUtc(
                mood.RecordedAt.Kind == DateTimeKind.Local ? mood.RecordedAt.ToUniversalTime() : mood.RecordedAt, zone))];
        }
        catch (Exception readError) when (readError is not OperationCanceledException)
        {
            BestEffort.Report(readError);
            return [];
        }
    }
}
