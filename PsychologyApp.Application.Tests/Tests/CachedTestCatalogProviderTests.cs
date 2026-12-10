using Moq;
using PsychologyApp.Application.Abstractions.Integration;
using PsychologyApp.Application.Models.Tests;
using PsychologyApp.Application.Tests;
using Xunit;

namespace PsychologyApp.Application.Tests.Tests;

public sealed class CachedTestCatalogProviderTests
{
    [Fact]
    public async Task LoadAllAsync_LoadsInnerProviderOnlyOnceUntilInvalidated()
    {
        var inner = new Mock<ITestCatalogProvider>();
        inner.Setup(p => p.LoadAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([CreateDefinition("beck")]);

        var cache = new CachedTestCatalogProvider(inner.Object);

        IReadOnlyList<TestDefinition> first = await cache.LoadAllAsync();
        IReadOnlyList<TestDefinition> second = await cache.LoadAllAsync();

        Assert.Single(first);
        Assert.Single(second);
        inner.Verify(p => p.LoadAllAsync(It.IsAny<CancellationToken>()), Times.Once);

        cache.Invalidate();
        await cache.LoadAllAsync();
        inner.Verify(p => p.LoadAllAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task ChangingLanguageDuringLoadDoesNotReturnThePreviousCatalog()
    {
        var oldLoad = new TaskCompletionSource<IReadOnlyList<TestDefinition>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var inner = new Mock<ITestCatalogProvider>();
        inner.SetupSequence(p => p.LoadAllAsync(It.IsAny<CancellationToken>()))
            .Returns(oldLoad.Task)
            .ReturnsAsync([CreateDefinition("English")]);
        string language = "ru";
        var cache = new CachedTestCatalogProvider(inner.Object, () => language);

        Task<IReadOnlyList<TestDefinition>> first = cache.LoadAllAsync();
        language = "en";
        cache.Invalidate();
        Task<IReadOnlyList<TestDefinition>> second = cache.LoadAllAsync();
        oldLoad.SetResult([CreateDefinition("Russian")]);

        Assert.Equal("Russian", Assert.Single(await first).TestId);
        Assert.Equal("English", Assert.Single(await second).TestId);
    }

    [Fact]
    public async Task Invalidate_ForcesReload()
    {
        var inner = new Mock<ITestCatalogProvider>();
        inner.SetupSequence(p => p.LoadAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([CreateDefinition("beck")])
            .ReturnsAsync([CreateDefinition("gad7")]);

        var cache = new CachedTestCatalogProvider(inner.Object);
        Assert.Equal("beck", (await cache.LoadAllAsync())[0].TestId);

        cache.Invalidate();
        Assert.Equal("gad7", (await cache.LoadAllAsync())[0].TestId);
    }

    private static TestDefinition CreateDefinition(string testId) => new()
    {
        TestId = testId,
        Title = testId,
        Subtitle = "Sub",
        Description = "Desc",
        Comment = "Note",
        Algorithm = ["Step"],
        Kind = TestKind.Questionnaire,
        AnalyzerId = testId
    };
}
