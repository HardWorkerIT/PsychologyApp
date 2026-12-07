using Microsoft.Maui.Storage;
using PsychologyApp.Application.DataBackup;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;

namespace PsychologyApp.Presentation.Shared.Platform;

internal sealed class MauiBackupFilePicker : IBackupFilePicker
{
    public async Task<string?> ReadAsync(string title, CancellationToken cancellationToken)
    {
        FileResult? file = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = title });
        if (file is null)
        {
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();
        await using Stream stream = await file.OpenReadAsync();
        return await Task.Run(() => BackupFileReader.ReadAsync(stream, cancellationToken), cancellationToken);
    }
}
