using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using PsychologyApp.Application.Abstractions.Startup;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Application.Abstractions.Integration;
using PsychologyApp.Application.Configuration;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.Practice;
using PsychologyApp.Application.Quot;
using PsychologyApp.Presentation.Shared.Abstractions;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Features.ManageQuotes;
using PsychologyApp.Presentation.Features.RunTests;
using PsychologyApp.Presentation.Shared.Services.Clipboard;
using PsychologyApp.Presentation.Shared.Services.Toasts;
using PsychologyApp.Presentation.Entities.Quote;
using PsychologyApp.Presentation.Pages.ManageQuotes.QuoteFeed;
using PsychologyApp.Presentation.Features.ManageQuotes.Index;
using PsychologyApp.Presentation.Shared.Services.Preferences;
using Xunit;

namespace PsychologyApp.Presentation.Tests;

[Collection("Localization")]
public sealed class QuoteViewModelTests
{
    [Fact]
    public async Task FirstOpen_PopulatesTheGeneralFeedWhenOnlyTheDailyQuoteIsStored()
    {
        QuotDTO daily = new() { QuotId = 1, Text = "Daily quote", Title = "Author" };
        QuotDTO another = new() { QuotId = 2, Text = "Another quote", Title = "Author" };
        var quotService = CreateQuotServiceMock();
        quotService.Setup(s => s.GetDailyQuoteAsync(It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(daily);
        IReadOnlyList<QuotDTO> unread = [daily];
        quotService.Setup(s => s.GetUnreadAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => unread);
        quotService.Setup(s => s.EnsureUnreadQuotesInFeedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Callback(() => unread = [another, daily])
            .Returns(Task.CompletedTask);
        QuoteViewModel viewModel = CreateViewModel(quotService.Object);

        await viewModel.EnsureInitializedAsync();

        Assert.True(viewModel.IsDone);
        Assert.Equal(daily.Text, viewModel.DailyQuoteText);
        Assert.Equal(another.Text, Assert.Single(viewModel.DisplayItems).Text);
    }

    [Fact]
    public async Task Reload_DoesNotCallLoadSingleAsync()
    {
        var quotService = CreateQuotServiceMock();
        QuoteViewModel viewModel = CreateViewModel(quotService.Object);
        await viewModel.EnsureInitializedAsync();
        await WaitForStateAsync(viewModel);

        quotService.Invocations.Clear();

        viewModel.Reload?.Execute(null);
        await WaitForStateAsync(viewModel);

        quotService.Verify(s => s.TryLoadSingleAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CancellingTheFirstQuoteLoadLeavesARetryAndDoesNotMarkTheEmptyFeedAsLoaded()
    {
        var quotService = CreateQuotServiceMock();
        TaskCompletionSource<QuotDTO?> pendingQuote = new(TaskCreationOptions.RunContinuationsAsynchronously);
        quotService.Setup(s => s.GetDailyQuoteAsync(It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .Returns(pendingQuote.Task);
        QuoteViewModel viewModel = CreateViewModel(quotService.Object);

        Task loading = viewModel.EnsureInitializedAsync();
        Assert.IsType<Command>(viewModel.Cancel).Execute(null);
        pendingQuote.SetResult(null);
        await loading;

        Assert.False(viewModel.HasInitialized);
        Assert.True(viewModel.IsFail);
        Assert.Empty(viewModel.DisplayItems);

        await viewModel.ReloadFromPullAsync();

        Assert.True(viewModel.HasInitialized);
        Assert.NotEmpty(viewModel.DisplayItems);
    }

    [Fact]
    public async Task LikeCommand_NotifiesFavoritesChanged()
    {
        var quotService = CreateQuotServiceMock();
        var notifier = new QuotesChangeNotifier();
        int notifications = 0;
        notifier.FavoritesChanged += () => notifications++;

        QuoteViewModel viewModel = CreateViewModel(quotService.Object, notifier);
        await viewModel.EnsureInitializedAsync();
        await WaitForStateAsync(viewModel);

        Assert.NotEmpty(viewModel.DisplayItems);
        viewModel.DisplayItems[0].LikeCommand?.Execute(null);
        await WaitUntilAsync(() => notifications >= 1);

        Assert.Equal(1, notifications);
        quotService.Verify(
            s => s.MarkAsFavouriteAsync(1, true, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public void Constructor_DoesNotLoadUntilEnsureInitialized()
    {
        Mock<IQuotService> quotService = CreateQuotServiceMock();
        QuoteViewModel viewModel = CreateViewModel(quotService.Object);

        Assert.False(viewModel.HasInitialized);
        Assert.False(viewModel.IsDone);
        quotService.Verify(
            s => s.GetAllAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public void SearchQuery_WhenSet_EntersSearchMode()
    {
        QuoteViewModel viewModel = CreateViewModel(CreateQuotServiceMock().Object);

        Assert.False(viewModel.IsSearching);
        Assert.True(viewModel.IsFeedFiltersVisible);

        viewModel.SearchQuery = "wisdom";

        Assert.True(viewModel.IsSearching);
        Assert.False(viewModel.IsFeedFiltersVisible);
    }

    [Fact]
    public async Task SelectFeedCommand_Favorites_LoadsFavoritesFeed()
    {
        Mock<IQuotService> quotService = CreateQuotServiceMock();
        quotService
            .Setup(s => s.GetFavouritesAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new QuotDTO
                {
                    QuotId = 99,
                    Text = "Favorite quote",
                    Title = "Author",
                    Theme = "wisdom",
                    IsFavourite = true,
                    IsReaded = false
                }
            ]);

        QuoteViewModel viewModel = CreateViewModel(quotService.Object);
        await viewModel.EnsureInitializedAsync();
        await WaitForStateAsync(viewModel);

        quotService.Invocations.Clear();
        viewModel.SelectFeedCommand.Execute("favorites");
        await WaitForStateAsync(viewModel);

        Assert.Equal(QuoteFeedMode.Favorites, viewModel.FeedMode);
        quotService.Verify(
            s => s.GetFavouritesAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
        quotService.Verify(
            s => s.GetUnreadAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SelectFeedCommand_ForYou_WhenThemedQuotesEmpty_ShowsForYouEmptyState()
    {
        Mock<IQuotService> quotService = CreateQuotServiceMock();
        quotService
            .Setup(s => s.GetUnreadByThemesAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<QuotDTO>());

        QuoteViewModel viewModel = CreateViewModel(quotService.Object);
        await viewModel.EnsureInitializedAsync();
        await WaitForStateAsync(viewModel);

        quotService.Invocations.Clear();
        viewModel.SelectFeedCommand.Execute("for-you");
        // The first load already left the view model done, so wait for the switched feed itself.
        await WaitUntilAsync(() => viewModel.ShowForYouEmpty);

        Assert.Equal(QuoteFeedMode.ForYou, viewModel.FeedMode);
        Assert.Empty(viewModel.DisplayItems);
        quotService.Verify(
            s => s.GetUnreadAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static Mock<IQuotService> CreateQuotServiceMock()
    {
        var quotService = new Mock<IQuotService>();
        quotService
            .Setup(s => s.GetUnreadAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new QuotDTO
                {
                    QuotId = 1,
                    Text = "Test quote",
                    Title = "Author",
                    Theme = "wisdom",
                    IsFavourite = false,
                    IsReaded = false
                }
            ]);
        quotService
            .Setup(s => s.GetFavouritesAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<QuotDTO>());
        quotService
            .Setup(s => s.GetUnreadByThemesAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new QuotDTO
                {
                    QuotId = 2,
                    Text = "Themed quote",
                    Title = "Author",
                    Theme = "wisdom",
                    IsFavourite = false,
                    IsReaded = false
                }
            ]);
        quotService
            .Setup(s => s.EnsureThemedQuotesInFeedAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        quotService
            .Setup(s => s.TryLoadThemedSingleAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        quotService
            .Setup(s => s.TryLoadSingleAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        quotService
            .Setup(s => s.GetDailyQuoteAsync(It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((QuotDTO?)null);
        quotService
            .Setup(s => s.IsAllCaughtUpAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        quotService
            .Setup(s => s.MarkAsReadedAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        quotService
            .Setup(s => s.MarkAsFavouriteAsync(It.IsAny<long>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return quotService;
    }

    [Fact]
    public async Task A_language_only_previewed_in_settings_does_not_reseed_the_feed()
    {
        var quotService = CreateQuotServiceMock();
        quotService
            .Setup(s => s.ReseedFeedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        InMemoryUserPreferencesStore preferences = new();
        LanguageContentReloader languageReloader = CreateLanguageReloader(quotService.Object, preferences);

        QuoteViewModel viewModel = CreateViewModel(quotService.Object, languageReloader: languageReloader, preferences: preferences);
        await viewModel.EnsureInitializedAsync();
        await WaitForStateAsync(viewModel);
        quotService.Invocations.Clear();

        preferences.ApplyPreview(preferences.Load() with { Language = "en" });
        await languageReloader.EnsureReloadedAsync();

        quotService.Verify(
            s => s.ReseedFeedAsync(LanguageContentReloader.DefaultQuoteFeedCount, It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task A_saved_language_change_reseeds_the_feed_in_the_new_language()
    {
        var quotService = CreateQuotServiceMock();
        quotService
            .Setup(s => s.ReseedFeedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        InMemoryUserPreferencesStore preferences = new();
        LanguageContentReloader languageReloader = CreateLanguageReloader(quotService.Object, preferences);

        QuoteViewModel viewModel = CreateViewModel(quotService.Object, languageReloader: languageReloader, preferences: preferences);
        await viewModel.EnsureInitializedAsync();
        await WaitForStateAsync(viewModel);
        quotService.Invocations.Clear();

        preferences.Save(preferences.Load() with { Language = "en" });
        await languageReloader.EnsureReloadedAsync();

        quotService.Verify(
            s => s.ReseedFeedAsync(LanguageContentReloader.DefaultQuoteFeedCount, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ARetryAfterLanguageReseedFailureLoadsTheFeed()
    {
        var quotes = CreateQuotServiceMock();
        quotes.SetupSequence(service => service.ReseedFeedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("Temporary write failure"))
            .Returns(Task.CompletedTask);
        InMemoryUserPreferencesStore preferences = new();
        LanguageContentReloader reloader = CreateLanguageReloader(quotes.Object, preferences);
        QuoteViewModel viewModel = CreateViewModel(quotes.Object, languageReloader: reloader, preferences: preferences);
        await viewModel.EnsureInitializedAsync();

        preferences.Save(preferences.Load() with { Language = "en" });
        await ViewModels.VmTestHelpers.WaitUntilAsync(() => viewModel.IsFail);
        await viewModel.ReloadFromPullAsync();

        Assert.True(viewModel.IsDone);
        Assert.False(viewModel.IsFail);
        quotes.Verify(service => service.ReseedFeedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task FavoritesStartModeBelongsToTheRequestedQuoteScreen()
    {
        InMemoryUserPreferencesStore preferences = new();
        var quotes = CreateQuotServiceMock();
        QuoteViewModel favorites = CreateViewModel(quotes.Object, preferences: preferences, initialFeed: QuoteFeedMode.Favorites);
        QuoteViewModel catalog = CreateViewModel(quotes.Object, preferences: preferences);

        await favorites.EnsureInitializedAsync();
        await catalog.EnsureInitializedAsync();

        Assert.Equal(QuoteFeedMode.Favorites, favorites.FeedMode);
        Assert.Equal(QuoteFeedMode.All, catalog.FeedMode);
        Assert.True(favorites.FeedFilters.Single(filter => filter.Key == "favorites").IsSelected);
    }

    private static QuoteViewModel CreateViewModel(
        IQuotService quotService,
        IQuotesChangeNotifier? notifier = null,
        LanguageContentReloader? languageReloader = null,
        InMemoryUserPreferencesStore? preferences = null,
        QuoteFeedMode initialFeed = QuoteFeedMode.All)
    {
        var navigation = new Mock<INavigation>();
        var toast = new Mock<IToastService>();
        IOptions<AppSettings> settings = Options.Create(new AppSettings
        {
            SmallTimeoutMs = 5000,
            MiddleTimeoutMs = 10000
        });
        preferences ??= new InMemoryUserPreferencesStore();
        Mock<IUserProgressService> progress = new();
        progress.Setup(p => p.GetRecentMoodsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);

        return new QuoteViewModel(
            new TestNavigationService(navigation.Object),
            quotService,
            Mock.Of<IQuoteSearchService>(),
            NullLogger<QuoteViewModel>.Instance,
            toast.Object,
            settings,
            new QuoteFeedCoordinator(progress.Object, preferences),
            new QuoteItemCommandsFactory(
                quotService,
                notifier ?? new QuotesChangeNotifier(),
                Mock.Of<IAppClipboardService>(),
                toast.Object,
                settings,
                Mock.Of<IShareSheet>(),
                NullLogger<QuoteItemCommandsFactory>.Instance),
            TestDatabaseReady.CreateSignaled(),
            languageReloader ?? CreateLanguageReloader(quotService, preferences),
            preferences,
            initialFeed);
    }

    private static LanguageContentReloader CreateLanguageReloader(IQuotService quotService, IUserPreferencesStore preferences)
    {
        Mock<IAppStartupService> startup = new();
        startup.Setup(service => service.RefreshQuoteFeedAsync(It.IsAny<Func<string>>(), It.IsAny<CancellationToken>()))
            .Returns((Func<string> _, CancellationToken token) => quotService.ReseedFeedAsync(QuoteCatalogPolicy.DefaultFeedSeedCount, token));
        return new(
            quotService,
            new CachedQuotContentProvider(Mock.Of<IQuotContentProvider>()),
            new CachedTestCatalogProvider(Mock.Of<ITestCatalogProvider>()),
            new CachedTechniqueCatalogProvider(Mock.Of<ITechniqueCatalogProvider>()),
            Mock.Of<ITechniqueCatalogService>(),
            preferences, startup.Object);
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (int i = 0; i < 100 && !condition(); i++)
        {
            await Task.Delay(50);
        }

        Assert.True(condition());
    }

    private static async Task WaitForStateAsync(QuoteViewModel viewModel)
    {
        for (int i = 0; i < 100; i++)
        {
            if (viewModel.IsDone || viewModel.IsFail)
            {
                return;
            }

            await Task.Delay(50);
        }

        throw new TimeoutException("QuoteViewModel did not reach a terminal state.");
    }
}
