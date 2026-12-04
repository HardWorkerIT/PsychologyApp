namespace PsychologyApp.Presentation.Shared.Services.Notifications;

public interface IChatReminderScheduler
{
    bool IsSupported { get; }

    Task<bool> RequestPermissionIfNeededAsync(CancellationToken cancellationToken = default);

    void Schedule(DateTime fireAtLocal, string title, string body);

    /// <summary>Schedules a silent retry of reminder synchronization.</summary>
    void ScheduleRetry(DateTime fireAtLocal);

    void Cancel();
}
