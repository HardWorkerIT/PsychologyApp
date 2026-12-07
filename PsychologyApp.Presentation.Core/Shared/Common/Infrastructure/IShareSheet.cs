namespace PsychologyApp.Presentation.Shared.Common.Infrastructure;

/// <summary>Hands a local file to the platform share sheet. Kept as a port so export code stays MAUI-free.</summary>
public interface IShareSheet
{
    Task ShareFileAsync(string path, string title);
}
