using Microsoft.Extensions.Logging;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using Xunit;

namespace PsychologyApp.Presentation.Tests;

public sealed class DebugFileLoggerProviderTests
{
    [Fact]
    public async Task DisposeAsync_flushes_entries_that_are_still_queued()
    {
        string path = Path.Combine(Path.GetTempPath(), $"psychologyapp-log-{Guid.NewGuid():N}.log");
        try
        {
            await using (DebugFileLoggerProvider provider = new(path, LogLevel.Trace))
            {
                ILogger logger = provider.CreateLogger("Test.Category");
                logger.LogError("a queued entry");
            }

            string content = File.ReadAllText(path);
            Assert.Contains("Test.Category", content, StringComparison.Ordinal);
            Assert.Contains("a queued entry", content, StringComparison.Ordinal);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
