using System.Runtime.CompilerServices;
using Dapper;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using PsychologyApp.Application.Abstractions.Persistence;
using PsychologyApp.Application.Configuration;
using PsychologyApp.Infrastructure.Data;
using PsychologyApp.Infrastructure.Data.Context;
using PsychologyApp.Infrastructure.Data.Sql;

namespace PsychologyApp.Infrastructure.Data.Repositories.Quots;

public sealed class QuoteCatalogVersionStore(
    IDbConnectionFactory connectionFactory,
    IOptions<AppSettings> settings) : IQuoteCatalogVersionStore
{
    private const string Key = "QuoteCatalogVersion";
    private int CommandTimeoutSeconds => settings.Value.DbCommandTimeoutSeconds;

    public async Task<QuoteCatalogStamp> GetAsync(CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        string? value = await connection.ExecuteScalarAsync<string?>(DapperCommandFactory.Create(
            "SELECT Value FROM AppMetadata WHERE Key = @key;",
            new { key = Key },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        string[] fields = value?.Split(':', 2) ?? [];
        return fields.Length > 0 && int.TryParse(fields[0], out int version)
            ? new QuoteCatalogStamp(version, fields.Length == 2 ? fields[1] : null)
            : default;
    }

    public async Task SetAsync(QuoteCatalogStamp stamp, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(DapperCommandFactory.Create(
            """
            INSERT INTO AppMetadata (Key, Value)
            VALUES (@key, @value)
            ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value;
            """,
            new { key = Key, value = FormattableString.Invariant($"{stamp.Version}:{stamp.Language}") },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    private ConfiguredTaskAwaitable<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken) =>
        SqliteOperationLane.OpenAsync(connectionFactory, cancellationToken);

    private ConfiguredTaskAwaitable<SqliteConnection> OpenReadConnectionAsync(CancellationToken cancellationToken) =>
        SqliteOperationLane.OpenAsync(connectionFactory, cancellationToken, readOnly: true);
}
