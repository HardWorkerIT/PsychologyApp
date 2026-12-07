using Microsoft.Maui.ApplicationModel;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;

namespace PsychologyApp.Presentation.Shared.Platform;

/// <summary>The MAUI implementation of <see cref="IAppBrowser"/>.</summary>
internal sealed class MauiAppBrowser : IAppBrowser
{
    public Task<bool> OpenAsync(string url) => Browser.Default.OpenAsync(url, BrowserLaunchMode.SystemPreferred);
}
