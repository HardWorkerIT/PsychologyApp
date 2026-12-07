namespace PsychologyApp.Presentation.Shared.Common.Infrastructure;

/// <summary>Opens the platform share sheet with text or a local file.</summary>
public interface IShareSheet
{
    Task ShareFileAsync(string path, string title);
    Task ShareTextAsync(string text, string title);
}
