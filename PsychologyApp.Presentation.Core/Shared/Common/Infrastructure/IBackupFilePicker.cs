namespace PsychologyApp.Presentation.Shared.Common.Infrastructure;

/// <summary>Reads the selected backup. Returns null when the user dismisses the picker.</summary>
public interface IBackupFilePicker
{
    Task<string?> ReadAsync(string title, CancellationToken cancellationToken);
}
