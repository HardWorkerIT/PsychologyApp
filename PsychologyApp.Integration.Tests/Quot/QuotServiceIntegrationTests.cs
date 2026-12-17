using Microsoft.Extensions.DependencyInjection;
using PsychologyApp.Application.Abstractions.Integration;
using PsychologyApp.Application.Abstractions.Persistence;
using PsychologyApp.Application.DataBackup;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.Quot;
using PsychologyApp.Testing.Data;
using Xunit;

namespace PsychologyApp.Integration.Tests.Quot;

public sealed class QuotServiceIntegrationTests : IAsyncLifetime
{
    private readonly SharedMemoryConnectionFactory _connectionFactory = new();
    private ServiceProvider _provider = null!;

    public Task InitializeAsync()
    {
        _provider = IntegrationTestServiceCollection.BuildCoreProvider(_connectionFactory, services =>
        {
            var inner = new FakeQuotContentProvider();
            IntegrationTestServiceCollection.ReplaceSingleton<IQuotContentProvider>(
                services,
                new CachedQuotContentProvider(inner));
        });
        return Task.CompletedTask;
    }

    [Fact]
    public async Task LoadSingleAsync_PersistsQuoteToDatabase()
    {
        IDatabaseInitializer initializer = _provider.GetRequiredService<IDatabaseInitializer>();
        IQuotService quotService = _provider.GetRequiredService<IQuotService>();

        await initializer.InitializeAsync();
        await quotService.LoadSingleAsync();

        IEnumerable<PsychologyApp.Application.Models.QuotDTO> quotes =
            await quotService.GetAllAsync(5);

        Assert.NotEmpty(quotes);
    }

    [Fact]
    public async Task PopulateUnreadFeed_PreservesFavoritesAndHistoryWhenTheCatalogIsExhausted()
    {
        await _provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();
        IQuotService quotService = _provider.GetRequiredService<IQuotService>();
        QuotDTO daily = Assert.IsType<QuotDTO>(await quotService.GetDailyQuoteAsync(new DateOnly(2026, 1, 1)));

        await quotService.EnsureUnreadQuotesInFeedAsync(20);
        var other = Assert.Single(await quotService.GetUnreadAsync(20), quote => quote.QuotId != daily.QuotId);
        await quotService.MarkAsReadedAsync(other.QuotId);
        await quotService.MarkAsFavouriteAsync(other.QuotId, true);

        await quotService.EnsureUnreadQuotesInFeedAsync(20);

        Assert.Equal(daily.QuotId, Assert.Single(await quotService.GetUnreadAsync(20)).QuotId);
        Assert.Equal(other.QuotId, Assert.Single(await quotService.GetFavouritesAsync(20)).QuotId);
        Assert.True(await quotService.IsAllCaughtUpAsync(dailyQuoteText: daily.Text));
    }

    [Fact]
    public async Task SingleQuotePreloadAndFallbackPreserveFavoritesWhenTheCatalogIsExhausted()
    {
        await _provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();
        IQuotService quotes = _provider.GetRequiredService<IQuotService>();
        await quotes.EnsureUnreadQuotesInFeedAsync(20);
        QuotDTO[] initial = (await quotes.GetUnreadAsync(20)).ToArray();
        QuotDTO favorite = initial[0];
        await quotes.MarkAsFavouriteAsync(favorite.QuotId, true);
        foreach (QuotDTO quote in initial)
        {
            await quotes.MarkAsReadedAsync(quote.QuotId);
        }

        await quotes.LoadSingleAsync();
        Assert.Equal(favorite.QuotId, Assert.Single(await quotes.GetFavouritesAsync(20)).QuotId);
        Assert.False(await quotes.TryLoadSingleAsync());

        Assert.Equal(favorite.QuotId, Assert.Single(await quotes.GetFavouritesAsync(20)).QuotId);
        Assert.Empty(await quotes.GetUnreadAsync(20));
        Assert.Equal(initial.Length, (await quotes.GetAllAsync(20)).Count());
    }

    [Fact]
    public async Task Reseed_WhenNewQuotesCannotBeWritten_PreservesThePreviousFeed()
    {
        await _provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();
        IQuotService quotes = _provider.GetRequiredService<IQuotService>();
        await quotes.EnsureUnreadQuotesInFeedAsync(20);
        QuotDTO[] previous = (await quotes.GetAllAsync(20)).ToArray();
        QuotDTO saved = previous[0];
        await quotes.MarkAsFavouriteAsync(saved.QuotId, true);

        await using (var connection = await _connectionFactory.CreateOpenConnectionAsync())
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "CREATE TRIGGER FailQuoteInsert BEFORE INSERT ON Quots BEGIN SELECT RAISE(ABORT, 'injected failure'); END;";
            await command.ExecuteNonQueryAsync();
        }

        await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => quotes.ReseedFeedAsync(20));

        Assert.Equal(previous.Select(quote => quote.QuotId), (await quotes.GetAllAsync(20)).Select(quote => quote.QuotId));
        Assert.Equal(saved.QuotId, Assert.Single(await quotes.GetFavouritesAsync(20)).QuotId);
    }

    [Fact]
    public async Task ReadingAQuoteDoesNotRewriteItsFavoriteFlag()
    {
        await _provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();
        IQuotService quotes = _provider.GetRequiredService<IQuotService>();
        await quotes.LoadSingleAsync();
        QuotDTO quote = Assert.Single(await quotes.GetUnreadAsync(20));
        await quotes.MarkAsFavouriteAsync(quote.QuotId, true);
        await using (var connection = await _connectionFactory.CreateOpenConnectionAsync())
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                CREATE TRIGGER BlockFavoriteWrites BEFORE UPDATE OF IsFavourite ON Quots
                BEGIN SELECT RAISE(ABORT, 'reading must not write the favorite flag'); END;
                """;
            await command.ExecuteNonQueryAsync();
        }

        await quotes.MarkAsReadedAsync(quote.QuotId);

        Assert.True(Assert.Single(await quotes.GetFavouritesAsync(20)).IsReaded);
    }

    [Fact]
    public async Task Reseed_FillsMissingAuthorAndThemeOfARestoredFavorite()
    {
        await _provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();
        IQuotService quotes = _provider.GetRequiredService<IQuotService>();
        QuotSeed seed = (await _provider.GetRequiredService<IQuotContentProvider>().LoadAllAsync())[0];
        await _provider.GetRequiredService<IBackupRepository>().ImportAsync(new AppBackupDTO
        {
            FavoriteQuoteTexts = [seed.Text]
        });
        QuotDTO restored = Assert.Single(await quotes.GetFavouritesAsync(20));

        await quotes.ReseedFeedAsync(20);

        QuotDTO favorite = Assert.Single(await quotes.GetFavouritesAsync(20));
        Assert.Equal(restored.QuotId, favorite.QuotId);
        Assert.Equal(seed.Author, favorite.Title);
        Assert.Equal(seed.Theme, favorite.Theme);
        Assert.True(favorite.IsReaded);
    }

    [Fact]
    public async Task Reseed_UpdatesTheAuthorOfAnExistingFavorite()
    {
        await _provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();
        IQuotService quotes = _provider.GetRequiredService<IQuotService>();
        QuotSeed seed = (await _provider.GetRequiredService<IQuotContentProvider>().LoadAllAsync())[0];
        await quotes.AddSingleAsync(new QuotDTO
        {
            Title = "Outdated author",
            Theme = seed.Theme,
            Text = seed.Text,
            IsReaded = true
        });
        QuotDTO original = Assert.Single(await quotes.GetAllAsync(20));
        await quotes.MarkAsFavouriteAsync(original.QuotId, true);

        await quotes.ReseedFeedAsync(20);

        QuotDTO favorite = Assert.Single(await quotes.GetFavouritesAsync(20));
        Assert.Equal(original.QuotId, favorite.QuotId);
        Assert.Equal(seed.Author, favorite.Title);
        Assert.True(favorite.IsReaded);
    }

    [Fact]
    public async Task Reseed_KeepsTheOriginalFavoriteEvenWhenItIsMissingFromTheCatalog()
    {
        await _provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();
        IQuotService quotes = _provider.GetRequiredService<IQuotService>();
        await quotes.AddSingleAsync(new QuotDTO
        {
            Title = "Original author",
            Theme = "hope",
            Text = "A quote from an older catalog",
            IsReaded = true
        });
        QuotDTO original = Assert.Single(await quotes.GetAllAsync(20));
        await quotes.MarkAsFavouriteAsync(original.QuotId, true);

        await quotes.ReseedFeedAsync(20);

        Assert.Equal(2, (await quotes.GetUnreadAsync(20)).Count());
        QuotDTO favorite = Assert.Single(await quotes.GetFavouritesAsync(20));
        Assert.Equal(original.QuotId, favorite.QuotId);
        Assert.Equal(original.Title, favorite.Title);
        Assert.True(favorite.IsReaded);
    }

    [Fact]
    public async Task Reseed_DoesNotReinterpretOrDeleteUnversionedFavoriteIndices()
    {
        await _provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();
        await using (var connection = await _connectionFactory.CreateOpenConnectionAsync())
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "INSERT INTO AppMetadata(Key, Value) VALUES ('FavoriteQuoteIndices', '0,1');";
            await command.ExecuteNonQueryAsync();
        }

        IQuotService quotes = _provider.GetRequiredService<IQuotService>();
        await quotes.ReseedFeedAsync(20);

        Assert.Empty(await quotes.GetFavouritesAsync(20));
        await using var reopened = await _connectionFactory.CreateOpenConnectionAsync();
        await using var read = reopened.CreateCommand();
        read.CommandText = "SELECT Value FROM AppMetadata WHERE Key = 'FavoriteQuoteIndices';";
        Assert.Equal("0,1", await read.ExecuteScalarAsync());
    }

    public async Task DisposeAsync()
    {
        await _connectionFactory.DisposeAsync();
        await _provider.DisposeAsync();
    }

    private sealed class FakeQuotContentProvider : IQuotContentProvider
    {
        public Task<IReadOnlyList<QuotSeed>> LoadAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<QuotSeed>>(
            [
                new QuotSeed("Title", "Text", "Theme"),
                new QuotSeed("Another title", "Another text", "Theme")
            ]);
    }
}
