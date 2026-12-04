namespace PsychologyApp.Application.DataBackup;

/// <summary>Orders backup restores with operations that read existing state before saving it.</summary>
public sealed class BackupMutationGate : IDisposable
{
    internal SemaphoreSlim Chat { get; } = new(1, 1);
    internal SemaphoreSlim BodyLog { get; } = new(1, 1);
    internal SemaphoreSlim Reading { get; } = new(1, 1);
    internal SemaphoreSlim ExposurePlan { get; } = new(1, 1);
    internal SemaphoreSlim SafetyPlan { get; } = new(1, 1);
    internal SemaphoreSlim TherapyProgram { get; } = new(1, 1);

    internal async Task<T> RunRestoreAsync<T>(Func<Task<T>> restore, CancellationToken cancellationToken)
    {
        SemaphoreSlim[] locks = [Chat, BodyLog, Reading, ExposurePlan, SafetyPlan, TherapyProgram];
        int acquired = 0;
        try
        {
            for (; acquired < locks.Length; acquired++)
            {
                await locks[acquired].WaitAsync(cancellationToken).ConfigureAwait(false);
            }

            return await restore().ConfigureAwait(false);
        }
        finally
        {
            while (acquired > 0)
            {
                locks[--acquired].Release();
            }
        }
    }

    public void Dispose()
    {
        Chat.Dispose();
        BodyLog.Dispose();
        Reading.Dispose();
        ExposurePlan.Dispose();
        SafetyPlan.Dispose();
        TherapyProgram.Dispose();
    }
}
