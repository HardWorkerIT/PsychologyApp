using Dapper;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using PsychologyApp.Application.Abstractions.Persistence;
using PsychologyApp.Application.Configuration;
using PsychologyApp.Application.Exceptions;
using PsychologyApp.Domain.Entities;
using PsychologyApp.Infrastructure.Data;
using PsychologyApp.Infrastructure.Data.Repositories.Base;
using PsychologyApp.Infrastructure.Data.Sql;

namespace PsychologyApp.Infrastructure.Data.Repositories.Quots;

public sealed class QuotRepository : BaseRepository<Quot>, IQuotRepository
{
    public QuotRepository(IDbConnectionFactory connectionFactory, IOptions<AppSettings> settings)
        : base(connectionFactory, EntitySqlMaps.Quot, settings)
    {
    }

    public async Task<IEnumerable<Quot>> GetUnreadLatestAsync(int count, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await connection.QueryAsync<Quot>(DapperCommandFactory.Create(
            "SELECT * FROM Quots WHERE IsReaded = 0 ORDER BY QuotId DESC LIMIT @count;",
            new { count },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<IEnumerable<Quot>> GetLatestAsync(int count, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await connection.QueryAsync<Quot>(DapperCommandFactory.Create(
            "SELECT * FROM Quots ORDER BY QuotId DESC LIMIT @count;",
            new { count },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<IEnumerable<Quot>> GetFavouritesAsync(int count, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await connection.QueryAsync<Quot>(DapperCommandFactory.Create(
            "SELECT * FROM Quots WHERE IsFavourite = 1 ORDER BY QuotId DESC LIMIT @count;",
            new { count },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<IEnumerable<Quot>> GetUnreadByThemesAsync(
        IReadOnlyList<string> themes,
        int count,
        CancellationToken cancellationToken = default)
    {
        if (themes.Count == 0)
        {
            return [];
        }

        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await connection.QueryAsync<Quot>(DapperCommandFactory.Create(
            "SELECT * FROM Quots WHERE IsReaded = 0 AND Theme IN @themes ORDER BY QuotId DESC LIMIT @count;",
            new { themes, count },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<IEnumerable<Quot>> GetReadByThemesAsync(
        IReadOnlyList<string> themes,
        int count,
        CancellationToken cancellationToken = default)
    {
        if (themes.Count == 0)
        {
            return [];
        }

        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await connection.QueryAsync<Quot>(DapperCommandFactory.Create(
            "SELECT * FROM Quots WHERE IsReaded = 1 AND Theme IN @themes ORDER BY QuotId DESC LIMIT @count;",
            new { themes, count },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<IEnumerable<Quot>> GetByThemeAsync(
        string theme,
        int count,
        CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await connection.QueryAsync<Quot>(DapperCommandFactory.Create(
            "SELECT * FROM Quots WHERE Theme = @theme ORDER BY QuotId DESC LIMIT @count;",
            new { theme, count },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<Quot?> GetByTextAsync(string text, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await connection.QueryFirstOrDefaultAsync<Quot>(DapperCommandFactory.Create(
            "SELECT * FROM Quots WHERE Text = @text ORDER BY QuotId DESC LIMIT 1;",
            new { text },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<bool> SetReadAsync(long quotId, bool isRead, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        int affected = await connection.ExecuteAsync(DapperCommandFactory.Create(
            "UPDATE Quots SET IsReaded = @isRead WHERE QuotId = @quotId;",
            new { isRead, quotId }, commandTimeout: CommandTimeoutSeconds, cancellationToken: cancellationToken))
            .ConfigureAwait(false);
        return affected > 0;
    }

    public async Task<bool> SetFavouriteAsync(long quotId, bool isFavourite, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        await using SqliteTransaction transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            string? text = await connection.QuerySingleOrDefaultAsync<string?>(DapperCommandFactory.Create(
                "SELECT Text FROM Quots WHERE QuotId = @quotId;",
                new { quotId },
                transaction,
                CommandTimeoutSeconds,
                cancellationToken)).ConfigureAwait(false);
            if (text is null)
            {
                await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                return false;
            }

            int affected = await connection.ExecuteAsync(DapperCommandFactory.Create(
                "UPDATE Quots SET IsFavourite = @isFavourite WHERE QuotId = @quotId;",
                new { quotId, isFavourite },
                transaction,
                CommandTimeoutSeconds,
                cancellationToken)).ConfigureAwait(false);
            if (affected != 1)
            {
                throw new PersistenceException("The quote favorite state could not be updated.");
            }

            if (!string.IsNullOrWhiteSpace(text))
            {
                string? existing = await connection.ExecuteScalarAsync<string?>(DapperCommandFactory.Create(
                    "SELECT Value FROM AppMetadata WHERE Key = @key;",
                    new { key = FavoriteQuoteTextsCodec.MetadataKey },
                    transaction,
                    CommandTimeoutSeconds,
                    cancellationToken)).ConfigureAwait(false);
                HashSet<string> texts = FavoriteQuoteTextsCodec.Decode(existing);

                bool changed;
                if (isFavourite)
                {
                    changed = texts.Add(text);
                }
                else
                {
                    int anotherFavourite = await connection.ExecuteScalarAsync<int>(DapperCommandFactory.Create(
                        "SELECT EXISTS(SELECT 1 FROM Quots WHERE QuotId <> @quotId AND Text = @text AND IsFavourite = 1);",
                        new { quotId, text },
                        transaction,
                        CommandTimeoutSeconds,
                        cancellationToken)).ConfigureAwait(false);
                    changed = anotherFavourite == 0 && texts.Remove(text);
                }

                if (changed)
                {
                    await connection.ExecuteAsync(DapperCommandFactory.Create(
                        """
                        INSERT INTO AppMetadata (Key, Value) VALUES (@key, @value)
                        ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value;
                        """,
                        new { key = FavoriteQuoteTextsCodec.MetadataKey, value = FavoriteQuoteTextsCodec.Encode(texts) },
                        transaction,
                        CommandTimeoutSeconds,
                        cancellationToken)).ConfigureAwait(false);
                }
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
            throw;
        }
    }

    public async Task<int> CountAllAsync(CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<int>(DapperCommandFactory.Create(
            "SELECT COUNT(*) FROM Quots;",
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<int> CountUnreadAsync(CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<int>(DapperCommandFactory.Create(
            "SELECT COUNT(*) FROM Quots WHERE IsReaded = 0;",
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task ResetReadStateAsync(CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(DapperCommandFactory.Create(
            "UPDATE Quots SET IsReaded = 0;",
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task ReplaceFeedAsync(
        IReadOnlyList<Quot> quotes,
        IReadOnlySet<string> favoriteTexts,
        CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        await using SqliteTransaction transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);

        Task<int> ExecuteAsync(string sql, object? parameters = null) =>
            connection.ExecuteAsync(DapperCommandFactory.Create(sql, parameters, transaction, CommandTimeoutSeconds, cancellationToken));

        if (favoriteTexts.Count > 0)
        {
            await ExecuteAsync("UPDATE Quots SET IsFavourite = 1 WHERE Text = @Text AND IsFavourite = 0;",
                favoriteTexts.Select(text => new { Text = text })).ConfigureAwait(false);
        }

        await ExecuteAsync("DELETE FROM Quots WHERE IsFavourite = 0;").ConfigureAwait(false);
        await ExecuteAsync("""
            INSERT INTO Quots (Title, Text, Theme, IsReaded, IsFavourite)
            VALUES (@Title, @Text, @Theme, @IsReaded, @IsFavourite)
            ON CONFLICT(Text) DO UPDATE SET
                Title = CASE WHEN excluded.Title <> '' THEN excluded.Title ELSE Quots.Title END,
                Theme = CASE WHEN Quots.Theme = '' THEN excluded.Theme ELSE Quots.Theme END
            WHERE (excluded.Title <> '' AND Quots.Title <> excluded.Title)
               OR (Quots.Theme = '' AND excluded.Theme <> '');
            """, quotes).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<string>> GetExistingTextsAsync(CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        IEnumerable<string> rows = await connection.QueryAsync<string>(DapperCommandFactory.Create(
            "SELECT DISTINCT Text FROM Quots;",
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        return rows.AsList();
    }

    public async Task<IReadOnlyList<string>> GetFavoriteTextsAsync(CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        IEnumerable<string> rows = await connection.QueryAsync<string>(DapperCommandFactory.Create(
            "SELECT DISTINCT Text FROM Quots WHERE IsFavourite = 1;",
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        return rows.AsList();
    }

    public async Task AddManyAsync(IReadOnlyList<Quot> quots, CancellationToken cancellationToken = default)
    {
        if (quots.Count == 0)
        {
            return;
        }

        if (quots.Count == 1)
        {
            await AddAsync(quots[0], cancellationToken).ConfigureAwait(false);
            return;
        }

        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        await using SqliteTransaction transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            await connection.ExecuteAsync(DapperCommandFactory.Create(
                EntitySqlMaps.Quot.InsertSql,
                quots,
                transaction,
                CommandTimeoutSeconds,
                cancellationToken)).ConfigureAwait(false);

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
            throw;
        }
    }
}
