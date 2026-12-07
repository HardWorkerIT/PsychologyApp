using PsychologyApp.Presentation.Shared.Common.Infrastructure;

namespace PsychologyApp.Presentation.Shared.Platform;

/// <summary>The MAUI implementation of <see cref="IAppFileSystem"/>.</summary>
internal sealed class MauiAppFileSystem : IAppFileSystem
{
    public string CacheDirectory => Microsoft.Maui.Storage.FileSystem.CacheDirectory;

    public string AppDataDirectory => Microsoft.Maui.Storage.FileSystem.AppDataDirectory;
}
