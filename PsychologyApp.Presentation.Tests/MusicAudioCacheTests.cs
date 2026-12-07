using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using Xunit;

namespace PsychologyApp.Presentation.Tests;

/// <summary>A file-system port backed by fixed directories, for the MAUI-free cache tests.</summary>
internal sealed class FakeAppFileSystem(string cacheDirectory, string appDataDirectory) : IAppFileSystem
{
    public string CacheDirectory { get; } = cacheDirectory;

    public string AppDataDirectory { get; } = appDataDirectory;
}

/// <summary>A cache pointed at a throwaway directory, for tests that need the type but not the download behaviour.</summary>
internal static class TestMusicCache
{
    internal static MusicAudioCache Create() => new(new FakeAppFileSystem(Path.GetTempPath(), Path.GetTempPath()));
}

[Collection("StaticShims")]
public sealed class MusicAudioCacheTests
{
    [Fact]
    public void IsCached_ReflectsRemovalOfAKnownTrack()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"music-cache-{Guid.NewGuid():N}");
        MusicAudioCache cache = new(new FakeAppFileSystem(directory, directory));
        string url = $"https://example.invalid/{Guid.NewGuid():N}.mp3";
        string file = cache.GetCachePath(url);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        try
        {
            File.WriteAllBytes(file, "ID3"u8.ToArray());
            Assert.True(cache.IsCached(url));

            File.Delete(file);

            Assert.False(cache.IsCached(url));
        }
        finally
        {
            File.Delete(file);
        }
    }
}
