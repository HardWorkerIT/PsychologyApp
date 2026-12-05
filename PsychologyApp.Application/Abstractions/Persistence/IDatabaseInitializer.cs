namespace PsychologyApp.Application.Abstractions.Persistence;

public interface IDatabaseInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
    /// <summary>
    /// Replaces the database with an empty one. <paramref name="whileExclusive"/> runs after the new schema is ready but before the
    /// exclusive database lane is released, so callers can clear related files and preferences before queued operations resume.
    /// </summary>
    /// <param name="afterDeletion">Runs after the original database is deleted, even if recreating the schema fails. Its argument tells whether the new schema is ready.</param>
    /// <param name="cancellationToken">Allows cancellation until the original database is deleted.</param>
    Task RecreateDatabaseAsync(Func<bool, Task>? afterDeletion = null, CancellationToken cancellationToken = default);
    Task ApplyMigrationsForAppVersionAsync(string appVersion, CancellationToken cancellationToken = default);
}
