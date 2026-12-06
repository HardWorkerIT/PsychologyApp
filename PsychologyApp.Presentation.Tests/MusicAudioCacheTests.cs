using PsychologyApp.Presentation.Shared.Common;
using Xunit;

namespace PsychologyApp.Presentation.Tests;

[Collection("StaticShims")]
public sealed class MusicAudioCacheTests
{
    [Fact]
    public void IsCached_ReflectsRemovalOfAKnownTrack()
    {
        string url = $"https://example.invalid/{Guid.NewGuid():N}.mp3";
        string file = MusicAudioCache.GetCachePath(url);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        try
        {
            File.WriteAllBytes(file, "ID3"u8.ToArray());
            Assert.True(MusicAudioCache.IsCached(url));

            File.Delete(file);

            Assert.False(MusicAudioCache.IsCached(url));
        }
        finally
        {
            File.Delete(file);
        }
    }
}
