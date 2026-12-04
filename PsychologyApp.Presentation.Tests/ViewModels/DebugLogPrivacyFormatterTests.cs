using Microsoft.Extensions.Logging;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using Xunit;

namespace PsychologyApp.Presentation.Tests;

public sealed class DebugLogPrivacyFormatterTests
{
    [Fact]
    public void Format_ExcludesStructuredValuesAndExceptionMessages()
    {
        const string privateText = "private journal text should never appear in logs";
        KeyValuePair<string, object?>[] state =
        [
            new("UserText", privateText),
            new("{OriginalFormat}", "Operation failed for {UserText}")
        ];

        string line = DebugLogPrivacyFormatter.Format(
            "PrivacyTest",
            LogLevel.Error,
            new EventId(42),
            state,
            new InvalidOperationException(privateText));

        Assert.Contains("Operation failed for {UserText}", line, StringComparison.Ordinal);
        Assert.Contains(nameof(InvalidOperationException), line, StringComparison.Ordinal);
        Assert.DoesNotContain(privateText, line, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LoggerRecoversWhenLogDirectoryIsUnavailableAtStartup()
    {
        string blockedDirectory = Path.GetTempFileName();
        string logPath = Path.Combine(blockedDirectory, "errors.log");
        try
        {
            using var provider = new DebugFileLoggerProvider(logPath, LogLevel.Warning);
            ILogger logger = provider.CreateLogger("RecoveryTest");
            logger.LogWarning("Directory unavailable");
            await Task.Delay(150);
            File.Delete(blockedDirectory);

            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            const string recovered = "Directory restored";
            logger.LogWarning(recovered);

            // Read after the append closes, even if Windows observed file creation before the write finished.
            while (true)
            {
                try
                {
                    if ((await File.ReadAllTextAsync(logPath, timeout.Token)).Contains(recovered, StringComparison.Ordinal))
                    {
                        break;
                    }
                }
                catch (IOException)
                {
                }
                await Task.Delay(25, timeout.Token);
            }
        }
        finally
        {
            if (Directory.Exists(blockedDirectory))
            {
                File.Delete(logPath);
                Directory.Delete(blockedDirectory);
            }
            else
            {
                File.Delete(blockedDirectory);
            }
        }
    }
}
