using PsychologyApp.Application.Abstractions.Persistence;
using PsychologyApp.Application.Chat;
using PsychologyApp.Domain.Notifications;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Services.Preferences;

namespace PsychologyApp.Presentation.Shared.Services.Notifications;

public sealed class ChatReminderCoordinator(
    IChatRepository chatRepository,
    IUserPreferencesStore preferencesStore,
    IChatReminderScheduler scheduler,
    TimeProvider? timeProvider = null) : IChatReminderCoordinator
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
        if (askPermission
            && ChatReminderPolicy.ShouldSchedule(initialState.ChatRemindersEnabled, initialState.HasCompletedOnboarding)
            && AppLanguages.HasChat(initialState.Language))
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

        // No reminder to talk in a language the chat is closed in.
        if (!ChatReminderPolicy.ShouldSchedule(state.ChatRemindersEnabled, state.HasCompletedOnboarding) || !AppLanguages.HasChat(state.Language))
        {
            scheduler.Cancel();
            return;
        }

        if (!permissionGranted)
        {
            scheduler.Cancel();
            return;
        }

        (bool historyRead, DateTime? lastActivityUtc) = await GetLastChatActivityUtcAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        state = preferencesStore.Load();
        if (!ChatReminderPolicy.ShouldSchedule(state.ChatRemindersEnabled, state.HasCompletedOnboarding)
            || !AppLanguages.HasChat(state.Language))
        {
            scheduler.Cancel();
            return;
        }

        if (!historyRead)
        {
            scheduler.ScheduleRetry(TimeZoneInfo.ConvertTime(_time.GetUtcNow().AddHours(ReadFailureRetryHours), _time.LocalTimeZone).DateTime);
            return;
        }

        DateTime? nextFireLocal = ChatReminderPolicy.ResolveNextFireLocal(
            state.ChatRemindersEnabled,
            state.HasCompletedOnboarding,
            lastActivityUtc,
            state.ChatReminderHour,
            _time.GetLocalNow().DateTime, _time.LocalTimeZone);

        if (nextFireLocal is null)
        {
            scheduler.Cancel();
            return;
        }

        scheduler.Schedule(nextFireLocal.Value, AppStrings.ChatReminderTitle, AppStrings.ChatReminderBody);
    }

    private async Task<(bool Succeeded, DateTime? LastActivityUtc)> GetLastChatActivityUtcAsync(CancellationToken cancellationToken)
    {
        try
        {
            IReadOnlyList<ChatSessionDTO> sessions = await chatRepository.GetSessionsAsync(cancellationToken);
            DateTime nowUtc = _time.GetUtcNow().UtcDateTime;
            DateTime? lastActivityUtc = sessions
                .Select(session => session.LastMessageAt)
                .Where(activity => activity <= nowUtc)
                .Max();
            return (true, lastActivityUtc);
        }
        catch (Exception readError) when (readError is not OperationCanceledException)
        {
            BestEffort.Report(readError);
            return (false, null);
        }
    }
}
