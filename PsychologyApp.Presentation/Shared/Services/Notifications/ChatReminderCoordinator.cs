using PsychologyApp.Application.Abstractions.Persistence;
using PsychologyApp.Application.Chat;
using PsychologyApp.Domain.Notifications;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Services.Preferences;

namespace PsychologyApp.Presentation.Shared.Services.Notifications;

public sealed class ChatReminderCoordinator(
    IChatRepository chatRepository,
    IUserPreferencesStore preferencesStore,
    IChatReminderScheduler scheduler) : IChatReminderCoordinator
{
    public Task SyncAsync(CancellationToken cancellationToken = default) => SyncAsync(askPermission: true, cancellationToken);

    public Task RescheduleAsync(CancellationToken cancellationToken = default) => SyncAsync(askPermission: false, cancellationToken);

    private async Task SyncAsync(bool askPermission, CancellationToken cancellationToken)
    {
        UserPreferencesState state = preferencesStore.Load();

        // No reminder to talk in a language the chat is closed in.
        if (!ChatReminderPolicy.ShouldSchedule(state.ChatRemindersEnabled, state.HasCompletedOnboarding) || !AppLanguages.HasChat(state.Language))
        {
            scheduler.Cancel();
            return;
        }

        if (askPermission && !await scheduler.RequestPermissionIfNeededAsync(cancellationToken))
        {
            scheduler.Cancel();
            return;
        }

        DateTime? lastActivityUtc = await GetLastChatActivityUtcAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        state = preferencesStore.Load();
        if (!AppLanguages.HasChat(state.Language))
        {
            scheduler.Cancel();
            return;
        }

        DateTime? nextFireLocal = ChatReminderPolicy.ResolveNextFireLocal(
            state.ChatRemindersEnabled,
            state.HasCompletedOnboarding,
            lastActivityUtc,
            state.ChatReminderHour,
            DateTime.Now);

        if (nextFireLocal is null)
        {
            scheduler.Cancel();
            return;
        }

        scheduler.Schedule(nextFireLocal.Value, AppStrings.ChatReminderTitle, AppStrings.ChatReminderBody);
    }

    private async Task<DateTime?> GetLastChatActivityUtcAsync(CancellationToken cancellationToken)
    {
        try
        {
            IReadOnlyList<ChatSessionDTO> sessions = await chatRepository.GetSessionsAsync(cancellationToken);
            DateTime nowUtc = DateTime.UtcNow;
            return sessions
                .Select(session => session.LastMessageAt)
                .Where(activity => activity <= nowUtc)
                .Max();
        }
        catch (Exception readError) when (readError is not OperationCanceledException)
        {
            BestEffort.Report(readError);
            return null;
        }
    }
}
