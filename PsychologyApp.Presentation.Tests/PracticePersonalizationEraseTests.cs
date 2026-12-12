using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Presentation.Features.RunTechniqueSession;
using PsychologyApp.Presentation.Shared.Services.Preferences;
using Xunit;

namespace PsychologyApp.Presentation.Tests;

public sealed class PracticePersonalizationEraseTests
{
    [Fact]
    public async Task EraseWaitsForTheLastProblemWriteAndClearsTheCachedText()
    {
        TaskCompletionSource releaseWrite = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<IUserProgressService> progress = new();
        progress.Setup(p => p.SaveSessionDraftAsync(RecentProblemStore.StorageKey, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(releaseWrite.Task);
        progress.Setup(p => p.GetSessionDraftAsync(RecentProblemStore.StorageKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        RecentProblemStore store = new(progress.Object, NullLogger<RecentProblemStore>.Instance);

        Task remember = store.RememberAsync("An old problem");
        Task prepare = store.PrepareForEraseAsync();
        Assert.False(prepare.IsCompleted);
        Assert.Empty(await store.GetAsync());
        await store.RememberAsync("An answer from the closing screen");
        releaseWrite.SetResult();
        await Task.WhenAll(remember, prepare);
        store.CompleteErase();

        Assert.Empty(await store.GetAsync());
        progress.Verify(p => p.SaveSessionDraftAsync(RecentProblemStore.StorageKey, It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ChipCountsFromBeforeEraseCannotBeWrittenToTheNewDatabase()
    {
        TaskCompletionSource releaseWrite = new(TaskCreationOptions.RunContinuationsAsynchronously);
        List<string> writes = [];
        Mock<IUserProgressService> progress = new();
        progress.Setup(p => p.GetSessionDraftAsync(ChipUsageStore.StorageKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        progress.Setup(p => p.SaveSessionDraftAsync(ChipUsageStore.StorageKey, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns((string _, string contents, CancellationToken _) =>
            {
                writes.Add(contents);
                return releaseWrite.Task;
            });
        ChipUsageStore store = new(progress.Object);
        await store.EnsureLoadedAsync();

        store.Typed("Question", ["Previously entered answer"]);
        Task prepare = store.PrepareForEraseAsync();
        Assert.False(prepare.IsCompleted);
        store.Typed("Question", ["Answer from the closing screen"]);
        releaseWrite.SetResult();
        await prepare;
        writes.Clear();
        store.CompleteErase();

        Assert.Empty(store.Counts);
        store.Typed("Question", ["Answer after erase"]);
        string persisted = Assert.Single(writes);
        Assert.Contains("Answer after erase", persisted);
        Assert.DoesNotContain("Previously entered answer", persisted);
        Assert.DoesNotContain("Answer from the closing screen", persisted);
    }
}
