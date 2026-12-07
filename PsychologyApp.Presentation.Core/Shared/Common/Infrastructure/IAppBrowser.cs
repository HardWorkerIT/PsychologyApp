namespace PsychologyApp.Presentation.Shared.Common.Infrastructure;

/// <summary>Opens a URL in the system browser. A port, so view models stay MAUI-free.</summary>
public interface IAppBrowser
{
    Task<bool> OpenAsync(string url);
}
