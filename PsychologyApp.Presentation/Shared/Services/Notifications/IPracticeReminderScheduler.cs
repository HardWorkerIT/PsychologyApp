using PsychologyApp.Domain.Practice;

namespace PsychologyApp.Presentation.Shared.Services.Notifications;

public interface IPracticeReminderScheduler
{
    bool IsSupported { get; }

    Task<bool> RequestPermissionIfNeededAsync(CancellationToken cancellationToken = default);

    void Cancel();

    void Schedule(DateTime fireLocal, TechniqueId techniqueId, string title, string body);

    /// <summary>Schedules a silent retry of reminder synchronization.</summary>
    void ScheduleRetry(DateTime fireAtLocal);
}
