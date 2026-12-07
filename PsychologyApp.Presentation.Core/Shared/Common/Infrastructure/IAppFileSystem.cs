namespace PsychologyApp.Presentation.Shared.Common.Infrastructure;

/// <summary>
/// The two app-writable directories the presentation layer needs. A port, so MAUI-free code (and the tests) can be
/// given the locations without depending on <c>Microsoft.Maui.Storage.FileSystem</c>.
/// </summary>
public interface IAppFileSystem
{
    string CacheDirectory { get; }

    string AppDataDirectory { get; }
}
