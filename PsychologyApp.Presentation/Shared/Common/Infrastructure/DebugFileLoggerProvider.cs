using System.Text;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;

namespace PsychologyApp.Presentation.Shared.Common.Infrastructure;

/// <summary>
/// Writes log entries to a local file: everything in Debug builds, warnings and errors in Release (where it is the only log there is).
/// Lines are queued and written by one background task, so logging never touches the disk on the caller's
/// (often the UI) thread.
/// </summary>
public sealed class DebugFileLoggerProvider : ILoggerProvider, IAsyncDisposable
{
    private const long MaxFileBytes = 2 * 1024 * 1024;
    private const int MaxEntryCharacters = 4096;
    private static readonly TimeSpan DrainTimeout = TimeSpan.FromSeconds(2);

    private readonly string _filePath;
    private readonly LogLevel _minimumLevel;
    private readonly Task _writeLoop;
    private readonly Channel<string> _lines = Channel.CreateBounded<string>(
        new BoundedChannelOptions(1024) { SingleReader = true, FullMode = BoundedChannelFullMode.DropOldest });

    /// <summary>Where Release builds keep warnings and errors, for the "share the error log" action.</summary>
    public static string ErrorLogPath => Path.Combine(FileSystem.AppDataDirectory, "logs", "app-errors.log");

    private static readonly object SyncWriteLock = new();

    /// <summary>Writes straight to disk (no queue): for a crash, where the process may be gone before the queue is drained.</summary>
    public static void AppendNow(string filePath, string text)
    {
        try
        {
            string entry = text.Length <= MaxEntryCharacters ? text : text[..MaxEntryCharacters];
            lock (SyncWriteLock)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
                long incomingBytes = Encoding.UTF8.GetByteCount(entry) + Encoding.UTF8.GetByteCount(Environment.NewLine);
                if (File.Exists(filePath) && new FileInfo(filePath).Length + incomingBytes > MaxFileBytes)
                {
                    File.Delete(filePath);
                }

                File.AppendAllText(filePath, entry + Environment.NewLine, Encoding.UTF8);
            }
        }
        catch
        {
            // Nothing more can be done while crashing.
        }
    }

    public DebugFileLoggerProvider(string filePath, LogLevel minimumLevel = LogLevel.Trace)
    {
        _filePath = filePath;
        _minimumLevel = minimumLevel;
        _writeLoop = Task.Run(WriteLoopAsync);
    }

    public ILogger CreateLogger(string categoryName) =>
        new DebugFileLogger(categoryName, _lines.Writer, _minimumLevel);

    public void Dispose() => _lines.Writer.TryComplete();

    public async ValueTask DisposeAsync()
    {
        Dispose();
        try
        {
            await _writeLoop.WaitAsync(DrainTimeout).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            // Leave draining to the sole writer. Waiting for the file lock here would defeat the deadline.
        }
    }

    private async Task WriteLoopAsync()
    {
        try
        {
            ChannelReader<string> reader = _lines.Reader;
            while (await reader.WaitToReadAsync().ConfigureAwait(false))
            {
                List<string> batch = [];
                while (reader.TryRead(out string? line))
                {
                    if (line is not null)
                    {
                        batch.Add(line);
                    }
                }

                try
                {
                    AppendBatch(batch);
                }
                catch
                {
                    // Keep the background writer alive if a single batch hits transient I/O errors.
                }
            }
        }
        catch
        {
            // Never fail the app because of log file I/O.
        }
    }

    private void AppendBatch(List<string> batch)
    {
        if (batch.Count == 0)
        {
            return;
        }

        string[] bounded = batch.Select(line => line.Length <= MaxEntryCharacters ? line : line[..MaxEntryCharacters]).ToArray();
        int first = 0;
        long batchBytes = bounded.Sum(line => (long)Encoding.UTF8.GetByteCount(line) + Encoding.UTF8.GetByteCount(Environment.NewLine));
        while (batchBytes > MaxFileBytes && first < bounded.Length)
        {
            batchBytes -= Encoding.UTF8.GetByteCount(bounded[first]) + Encoding.UTF8.GetByteCount(Environment.NewLine);
            first++;
        }

        string content = string.Join(Environment.NewLine, bounded.Skip(first)) + Environment.NewLine;
        lock (SyncWriteLock)
        {
            string? directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            long existingBytes = File.Exists(_filePath) ? new FileInfo(_filePath).Length : 0;
            if (existingBytes + Encoding.UTF8.GetByteCount(content) > MaxFileBytes)
            {
                File.WriteAllText(_filePath, content, Encoding.UTF8);
            }
            else
            {
                File.AppendAllText(_filePath, content, Encoding.UTF8);
            }
        }
    }

    private sealed class DebugFileLogger(string categoryName, ChannelWriter<string> lines, LogLevel minimumLevel) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None && logLevel >= minimumLevel;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            lines.TryWrite(DebugLogPrivacyFormatter.Format(categoryName, logLevel, eventId, state, exception));
        }
    }
}
