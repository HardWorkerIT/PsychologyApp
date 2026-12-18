using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Application.Abstractions.Integration;
using PsychologyApp.Application.Quot;
using PsychologyApp.Presentation.Entities.Quote;
using PsychologyApp.Presentation.Features.ManageQuotes;
using PsychologyApp.Presentation.Features.ManageQuotes.Index;
using PsychologyApp.Presentation.Shared.Services.Clipboard;
using PsychologyApp.Presentation.Shared.Services.Toasts;
using Xunit;

namespace PsychologyApp.Presentation.Tests;

public sealed class QuoteSearchControllerTests
{
    [Fact]
    public void SetFeedItems_SeparatesBannerAndNativeRowsAndPreservesQuoteOrder()
    {
        QuoteFeedState feedState = new();
        QuoteItem[] quotes = Enumerable.Range(1, 17)
            .Select(index => CreateFeedItem($"Quote {index}"))
            .ToArray();

        feedState.SetFeedItems(quotes);

        Assert.Equal(19, feedState.DisplayRows.Count);
        Assert.True(feedState.DisplayRows[3].IsBannerPlacement);
        Assert.True(feedState.DisplayRows[9].IsAdPlacement);
        Assert.Single(feedState.DisplayRows, row => row.IsBannerPlacement);
        Assert.Single(feedState.DisplayRows, row => row.IsAdPlacement);
        Assert.Equal(
            quotes.Select(quote => quote.Text),
            feedState.DisplayRows.Select(row => row.Quote).OfType<QuoteItem>().Select(quote => quote.Text));
    }

    [Fact]
    public void AppendItems_AddsAdRowWhenFeedReachesEightQuotes()
    {
        QuoteFeedState feedState = new();
        feedState.SetFeedItems(Enumerable.Range(1, 7).Select(index => CreateFeedItem($"Quote {index}")).ToArray());

        feedState.AppendItems([CreateFeedItem("Quote 8")]);

        Assert.Equal(10, feedState.DisplayRows.Count);
        Assert.True(feedState.DisplayRows[3].IsBannerPlacement);
        Assert.True(feedState.DisplayRows[9].IsAdPlacement);
        Assert.Equal(8, feedState.DisplayRows.Count(row => row.Quote is not null));
    }

    [Fact]
    public async Task SearchAsync_ReplacesDisplayItemsWithResults()
    {
        QuoteFeedState feedState = new();
        feedState.SetFeedItems([CreateFeedItem("Feed quote")]);
        Mock<IQuoteSearchService> searchService = new();
        searchService
            .Setup(s => s.SearchCatalogAsync("calm", It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Range(1, 12)
                .Select(index => new QuotSeed($"Author {index}", $"Calm quote {index}", "calm"))
                .ToArray());

        QuoteSearchController controller = CreateController(feedState, searchService.Object);
        controller.Query = "calm";
        await WaitForSearchAsync(controller);

        Assert.Equal(12, feedState.DisplayItems.Count);
        Assert.Equal("Calm quote 1", feedState.DisplayItems[0].Text);
        Assert.Equal("Calm quote 2", feedState.DisplayItems[1].Text);
        Assert.DoesNotContain(feedState.DisplayRows, row => row.IsBannerPlacement || row.IsAdPlacement);
    }

    [Fact]
    public async Task ClearQuery_RestoresFeedDisplay()
    {
        QuoteFeedState feedState = new();
        feedState.SetFeedItems([CreateFeedItem("Feed quote")]);
        TaskCompletionSource searchCleared = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<IQuoteSearchService> searchService = new();
        searchService
            .Setup(s => s.SearchCatalogAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new QuotSeed("A", "Result", "wisdom")]);

        QuoteSearchController controller = CreateController(
            feedState,
            searchService.Object,
            onSearchCleared: searchCleared.SetResult);
        controller.Query = "test";
        await WaitForSearchAsync(controller);
        controller.Query = string.Empty;
        await searchCleared.Task.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Single(feedState.DisplayItems);
        Assert.Equal("Feed quote", feedState.DisplayItems[0].Text);
    }

    [Fact]
    public async Task ClearQuery_CancelsAnInFlightSearch()
    {
        QuoteFeedState feedState = new();
        feedState.SetFeedItems([CreateFeedItem("Feed quote")]);
        TaskCompletionSource<CancellationToken> searchStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<IReadOnlyList<QuotSeed>> pendingResults = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource searchCleared = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<IQuoteSearchService> searchService = new();
        searchService
            .Setup(s => s.SearchCatalogAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns((string _, int _, CancellationToken cancellationToken) =>
            {
                searchStarted.TrySetResult(cancellationToken);
                return pendingResults.Task.WaitAsync(cancellationToken);
            });

        QuoteSearchController controller = CreateController(
            feedState,
            searchService.Object,
            onSearchCleared: searchCleared.SetResult);
        controller.Query = "test";
        CancellationToken searchToken = await searchStarted.Task.WaitAsync(TimeSpan.FromSeconds(3));

        controller.Query = string.Empty;
        await searchCleared.Task.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.True(searchToken.IsCancellationRequested);
        Assert.Single(feedState.DisplayItems);
        Assert.Equal("Feed quote", feedState.DisplayItems[0].Text);
        pendingResults.TrySetResult([new QuotSeed("A", "Stale result", "wisdom")]);
    }

    [Fact]
    public async Task CancellingNewQuery_RestoresFeedRatherThanOlderSearchResults()
    {
        QuoteFeedState feedState = new();
        feedState.SetFeedItems([CreateFeedItem("Feed quote")]);
        Mock<IQuoteSearchService> searchService = new();
        searchService.Setup(s => s.SearchCatalogAsync("first", It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new QuotSeed("A", "First result", "wisdom")]);
        QuoteSearchController controller = CreateController(feedState, searchService.Object);

        controller.Query = "first";
        await WaitForSearchAsync(controller);
        controller.Query = "second";
        controller.CancelPendingSearch();

        Assert.Empty(controller.Query);
        Assert.Equal("Feed quote", Assert.Single(feedState.DisplayItems).Text);
    }

    [Fact]
    public void FeedUpdatesDuringSearchAreOnlyShownAfterReturningToTheFeed()
    {
        QuoteFeedState feedState = new();
        feedState.SetDisplayItems([CreateFeedItem("Search result")]);

        feedState.SetFeedItems([CreateFeedItem("Refreshed feed")], isSearching: true);
        feedState.AppendItems([CreateFeedItem("Next quote")], isSearching: true);

        Assert.Equal("Search result", Assert.Single(feedState.DisplayItems).Text);

        feedState.RestoreFeedDisplay();
        Assert.Equal(new[] { "Refreshed feed", "Next quote" }, feedState.DisplayItems.Select(item => item.Text));
    }

    [Fact]
    public async Task RapidQueryChanges_OnlyLatestSearchIsApplied()
    {
        QuoteFeedState feedState = new();
        Mock<IQuoteSearchService> searchService = new();
        searchService
            .Setup(s => s.SearchCatalogAsync("first", It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new QuotSeed("A", "First", "wisdom")]);
        searchService
            .Setup(s => s.SearchCatalogAsync("second", It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new QuotSeed("B", "Second", "calm")]);

        QuoteSearchController controller = CreateController(feedState, searchService.Object);
        controller.Query = "first";
        controller.Query = "second";
        await WaitForSearchAsync(controller);

        Assert.Single(feedState.DisplayItems);
        Assert.Equal("Second", feedState.DisplayItems[0].Text);
        searchService.Verify(
            s => s.SearchCatalogAsync("first", It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
        searchService.Verify(
            s => s.SearchCatalogAsync("second", It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static async Task WaitForSearchAsync(QuoteSearchController controller)
    {
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(5));
        while (controller.IsSearchInFlight)
        {
            await Task.Delay(10, timeout.Token);
        }
    }

    private static QuoteSearchController CreateController(
        QuoteFeedState feedState,
        IQuoteSearchService searchService,
        Action? onSearchCleared = null)
    {
        QuoteItemCommandsFactory commandsFactory = new(
            Mock.Of<IQuotService>(),
            new QuotesChangeNotifier(),
            Mock.Of<IAppClipboardService>(),
            Mock.Of<IToastService>(),
            Microsoft.Extensions.Options.Options.Create(new PsychologyApp.Application.Configuration.AppSettings()),
            Mock.Of<IShareSheet>(),
            NullLogger<QuoteItemCommandsFactory>.Instance);

        return new QuoteSearchController(
            searchService,
            commandsFactory,
            feedState,
            NullLogger.Instance,
            onStateChanged: () => { },
            onSearchCleared: onSearchCleared ?? (() => { }),
            onFail: () => { });
    }

    private static QuoteItem CreateFeedItem(string text) =>
        new()
        {
            Id = 1,
            Text = text,
            Author = "Author",
            Theme = "wisdom"
        };
}
