using Microsoft.Maui.ApplicationModel.DataTransfer;
using PsychologyApp.Application.Models;
using PsychologyApp.Presentation.Features.ManageJournal;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using Xunit;

namespace PsychologyApp.Presentation.Tests;

[Collection("StaticShims")]
public sealed class JournalCsvExporterTests
{
    [Theory]
    [InlineData("=1+1")]
    [InlineData("  =1+1")]
    [InlineData("\t=1+1")]
    [InlineData("+SUM(A1:A2)")]
    [InlineData("-1+2")]
    [InlineData("@SUM(A1:A2)")]
    [InlineData("=HYPERLINK(\"https://example.invalid\",\"open\")")]
    public void BuildCsv_PrefixesSpreadsheetFormulasInUserNotes(string note)
    {
        string csv = JournalCsvExporter.BuildCsv([new MoodEntryDTO
        {
            MoodLevel = 3,
            Note = note,
            RecordedAt = DateTime.UtcNow
        }]);

        string normalized = note.TrimStart().Replace("\"", "\"\"", StringComparison.Ordinal);
        Assert.Contains("'" + normalized, csv, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Sharing_keeps_the_export_only_if_handed_to_the_share_sheet(bool shareFails)
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        Share.FileShareError = shareFails ? new IOException("Share unavailable") : null;
        try
        {
            SharedExportFile exportFile = new(new FakeAppFileSystem(directory, directory), new ShimShareSheet());
            Task sharing = JournalCsvExporter.ShareAsync([new MoodEntryDTO
            {
                MoodLevel = 3, Note = "private journal note", RecordedAt = DateTime.UtcNow
            }], exportFile);
            if (shareFails)
            {
                await Assert.ThrowsAsync<IOException>(() => sharing);
                Assert.Empty(Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories));
            }
            else
            {
                await sharing;
                string file = Assert.Single(Directory.EnumerateFiles(directory, "*.csv", SearchOption.AllDirectories));
                Assert.Contains("private journal note", await File.ReadAllTextAsync(file));
            }
        }
        finally
        {
            Share.FileShareError = null;
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task Sharing_does_not_open_the_share_sheet_when_cancelled_before_publish()
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        int previousShareCount = Share.Shared.Count;
        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();

        try
        {
            SharedExportFile exportFile = new(new FakeAppFileSystem(directory, directory), new ShimShareSheet());
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => JournalCsvExporter.ShareAsync(
                [new MoodEntryDTO { MoodLevel = 3, Note = "private journal note", RecordedAt = DateTime.UtcNow }],
                exportFile,
                cancellation.Token));

            Assert.Equal(previousShareCount, Share.Shared.Count);
            Assert.Empty(Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
