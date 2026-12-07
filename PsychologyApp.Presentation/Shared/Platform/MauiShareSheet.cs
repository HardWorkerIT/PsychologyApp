using Microsoft.Maui.ApplicationModel.DataTransfer;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;

namespace PsychologyApp.Presentation.Shared.Platform;

/// <summary>The MAUI implementation of <see cref="IShareSheet"/>.</summary>
internal sealed class MauiShareSheet : IShareSheet
{
    public Task ShareFileAsync(string path, string title) =>
        Share.Default.RequestAsync(new ShareFileRequest { Title = title, File = new ShareFile(path) });

    public Task ShareTextAsync(string text, string title) =>
        Share.Default.RequestAsync(new ShareTextRequest { Text = text, Title = title });
}
