using System.Text;

namespace PsychologyApp.Presentation.Shared.Common.Infrastructure;

/// <summary>Writes an export to a throwaway cache file, hands it to a recipient (share sheet or e-mail), and removes it
/// afterwards. MAUI-free: the cache directory comes from <see cref="IAppFileSystem"/> and the hand-off from
/// <see cref="IShareSheet"/>.</summary>
public sealed class SharedExportFile(IAppFileSystem fileSystem, IShareSheet shareSheet)
{
    private static readonly TimeSpan Retention = TimeSpan.FromMinutes(15);

    private string CacheRoot => Path.Combine(fileSystem.CacheDirectory, "shared-exports");

    public Task ShareAsync(string fileName, string content, string title, CancellationToken cancellationToken) =>
        DeliverAsync(fileName, content, path => shareSheet.ShareFileAsync(path, title), cancellationToken);

    public async Task DeliverAsync(string fileName, string content, Func<string, Task> handOff, CancellationToken cancellationToken)
    {
        // Independent paths keep a second export from replacing a file a recipient has yet to read.
        string directory = Path.Combine(CacheRoot, Guid.NewGuid().ToString("N"));
        string path = Path.Combine(directory, fileName);
        bool handedOff = false;
        try
        {
            Directory.CreateDirectory(directory);
            await AtomicFileWriter.WriteAllTextAsync(path, content, Encoding.UTF8, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            await handOff(path);
            // Android may report handoff before the receiving app has opened the file.
            handedOff = true;
            RemoveAfterDelayAsync(directory, Retention).FireAndForget();
        }
        finally
        {
            if (!handedOff)
            {
                TryRemove(directory);
            }
        }
    }

    public void ResumeCleanup()
    {
        string root = CacheRoot;
        if (!Directory.Exists(root))
        {
            return;
        }

        DateTime now = DateTime.UtcNow;
        foreach (DirectoryInfo directory in new DirectoryInfo(root).EnumerateDirectories())
        {
            if (!Guid.TryParseExact(directory.Name, "N", out _)
                || (directory.Attributes & FileAttributes.ReparsePoint) != 0)
            {
                continue;
            }

            TimeSpan delay = Retention - (now - directory.LastWriteTimeUtc);
            if (delay <= TimeSpan.Zero)
            {
                TryRemove(directory.FullName);
            }
            else
            {
                // A process that restarted before expiry must still remove the export when its time is up.
                RemoveAfterDelayAsync(directory.FullName, delay > Retention ? Retention : delay).FireAndForget();
            }
        }
    }

    private static async Task RemoveAfterDelayAsync(string directory, TimeSpan delay)
    {
        await Task.Delay(delay).ConfigureAwait(false);
        TryRemove(directory);
    }

    private static void TryRemove(string directory)
    {
        try
        {
            Directory.Delete(directory, recursive: true);
        }
        catch (DirectoryNotFoundException)
        {
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            BestEffort.Report(ex);
        }
    }
}
