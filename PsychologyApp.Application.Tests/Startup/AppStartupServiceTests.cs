using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using PsychologyApp.Application.Abstractions.Persistence;
using PsychologyApp.Application.Configuration;
using PsychologyApp.Application.Models.Practice;
using PsychologyApp.Application.Practice;
using PsychologyApp.Application.Quot;
using PsychologyApp.Application.Startup;
using Xunit;

namespace PsychologyApp.Application.Tests.Startup;

public class AppStartupServiceTests
{
    [Fact]
    public async Task InitializeAsync_WhenQuotePreloadFails_ContinuesWithoutThrowing()
    {
        var databaseInitializer = new Mock<IDatabaseInitializer>();
        var quotService = new Mock<IQuotService>();
        var quoteCatalogVersionStore = new Mock<IQuoteCatalogVersionStore>();
        var techniqueCatalogService = new Mock<ITechniqueCatalogService>();
        quoteCatalogVersionStore
            .Setup(s => s.GetAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QuoteCatalogStamp(QuoteCatalogPolicy.CurrentVersion, "ru"));
        quotService
            .Setup(s => s.LoadSingleAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("catalog empty"));
        techniqueCatalogService
            .Setup(s => s.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<BuiltInTechniqueDefinition>());

        var service = CreateService(
            databaseInitializer.Object,
            quotService.Object,
            quoteCatalogVersionStore.Object,
            techniqueCatalogService.Object);

        await service.InitializeAsync();
        await service.WarmupAsync();

        databaseInitializer.Verify(d => d.InitializeAsync(It.IsAny<CancellationToken>()), Times.Once);
        techniqueCatalogService.Verify(s => s.GetAllAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task InitializeAsync_WhenCatalogVersionIsOlder_ReseedsFeed()
    {
        var databaseInitializer = new Mock<IDatabaseInitializer>();
        var quotService = new Mock<IQuotService>();
        var quoteCatalogVersionStore = new Mock<IQuoteCatalogVersionStore>();
        var techniqueCatalogService = new Mock<ITechniqueCatalogService>();
        quoteCatalogVersionStore
            .Setup(s => s.GetAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QuoteCatalogStamp(QuoteCatalogPolicy.CurrentVersion - 1, "ru"));
        techniqueCatalogService
            .Setup(s => s.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<BuiltInTechniqueDefinition>());

        var service = CreateService(
            databaseInitializer.Object,
            quotService.Object,
            quoteCatalogVersionStore.Object,
            techniqueCatalogService.Object);

        await service.InitializeAsync();
        await service.WarmupAsync();

        quotService.Verify(
            s => s.ReseedFeedAsync(QuoteCatalogPolicy.DefaultFeedSeedCount, It.IsAny<CancellationToken>()),
            Times.Once);
        quoteCatalogVersionStore.Verify(
            s => s.SetAsync(new QuoteCatalogStamp(QuoteCatalogPolicy.CurrentVersion, "ru"), It.IsAny<CancellationToken>()),
            Times.Once);
        quotService.Verify(s => s.LoadSingleAsync(It.IsAny<CancellationToken>()), Times.Never);
        techniqueCatalogService.Verify(s => s.GetAllAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task InitializeAsync_WhenCatalogVersionIsCurrent_LoadsSingleQuote()
    {
        var databaseInitializer = new Mock<IDatabaseInitializer>();
        var quotService = new Mock<IQuotService>();
        var quoteCatalogVersionStore = new Mock<IQuoteCatalogVersionStore>();
        var techniqueCatalogService = new Mock<ITechniqueCatalogService>();
        quoteCatalogVersionStore
            .Setup(s => s.GetAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QuoteCatalogStamp(QuoteCatalogPolicy.CurrentVersion, "ru"));
        techniqueCatalogService
            .Setup(s => s.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<BuiltInTechniqueDefinition>());

        var service = CreateService(
            databaseInitializer.Object,
            quotService.Object,
            quoteCatalogVersionStore.Object,
            techniqueCatalogService.Object);

        await service.InitializeAsync();
        await service.WarmupAsync();
        await service.WarmupAsync();

        quotService.Verify(s => s.LoadSingleAsync(It.IsAny<CancellationToken>()), Times.Once);
        quotService.Verify(
            s => s.ReseedFeedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
        techniqueCatalogService.Verify(s => s.GetAllAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task WarmupRepairsAnOlderLanguageEvenWhenTheCatalogVersionMatches()
    {
        var quotes = new Mock<IQuotService>();
        var store = new Mock<IQuoteCatalogVersionStore>();
        store.Setup(s => s.GetAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QuoteCatalogStamp(QuoteCatalogPolicy.CurrentVersion, "ru"));
        AppStartupService service = CreateService(Mock.Of<IDatabaseInitializer>(), quotes.Object,
            store.Object, Mock.Of<ITechniqueCatalogService>());

        await service.WarmupAsync(() => "en");

        quotes.Verify(s => s.ReseedFeedAsync(QuoteCatalogPolicy.DefaultFeedSeedCount, It.IsAny<CancellationToken>()), Times.Once);
        store.Verify(s => s.SetAsync(new QuoteCatalogStamp(QuoteCatalogPolicy.CurrentVersion, "en"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AFailedReseedDoesNotMarkTheNewLanguageAsReady()
    {
        var quotes = new Mock<IQuotService>();
        quotes.Setup(s => s.ReseedFeedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("Temporary write failure"));
        var store = new Mock<IQuoteCatalogVersionStore>();
        AppStartupService service = CreateService(Mock.Of<IDatabaseInitializer>(), quotes.Object,
            store.Object, Mock.Of<ITechniqueCatalogService>());

        await Assert.ThrowsAsync<IOException>(() => service.RefreshQuoteFeedAsync(() => "en"));

        store.Verify(s => s.SetAsync(default, It.IsAny<CancellationToken>()), Times.Once);
        store.Verify(s => s.SetAsync(It.Is<QuoteCatalogStamp>(stamp => stamp.Language == "en"),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PauseWaitsForWarmupAndResumeAllowsWorkForTheReplacementDatabase()
    {
        TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource finish = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var catalog = new Mock<ITechniqueCatalogService>();
        catalog.Setup(s => s.GetAllAsync(It.IsAny<CancellationToken>())).Returns(async () =>
        {
            started.TrySetResult();
            await finish.Task;
            return Array.Empty<BuiltInTechniqueDefinition>();
        });
        AppStartupService service = CreateService(Mock.Of<IDatabaseInitializer>(), Mock.Of<IQuotService>(),
            Mock.Of<IQuoteCatalogVersionStore>(), catalog.Object);

        Task warmup = service.WarmupAsync();
        await started.Task.WaitAsync(TimeSpan.FromSeconds(3));
        Task drain = service.PauseWarmupAsync();
        Assert.False(drain.IsCompleted);
        await service.WarmupAsync().WaitAsync(TimeSpan.FromSeconds(3));
        finish.SetResult();
        await Task.WhenAll(warmup, drain).WaitAsync(TimeSpan.FromSeconds(3));

        service.ResumeWarmup();
        await service.WarmupAsync();
        catalog.Verify(s => s.GetAllAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    private static AppStartupService CreateService(
        IDatabaseInitializer databaseInitializer,
        IQuotService quotService,
        IQuoteCatalogVersionStore quoteCatalogVersionStore,
        ITechniqueCatalogService techniqueCatalogService) =>
        new(
            databaseInitializer,
            quotService,
            quoteCatalogVersionStore,
            techniqueCatalogService,
            Options.Create(new AppSettings { MiddleTimeoutMs = 1000 }),
            NullLogger<AppStartupService>.Instance);
}
