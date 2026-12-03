using PsychologyApp.Application.DataBackup;

namespace PsychologyApp.Application.Abstractions.Persistence;

/// <summary>Reads and restores consistent snapshots of the data included in a backup.</summary>
public interface IBackupRepository
{
    Task<AppBackupDTO> ReadExportSnapshotAsync(
        int rowLimit, int escalationLimit, long payloadLimit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Merges the backup in one transaction. Stable keys identify records that can be edited. Other records use their
    /// existing content and time rules. Practice and journal dates are preserved, and malformed future chat dates are corrected.
    /// </summary>
    Task<BackupImportResult> ImportAsync(AppBackupDTO backup, CancellationToken cancellationToken = default);
}
