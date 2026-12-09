namespace PsychologyApp.Application.Abstractions.Persistence;

public interface IQuoteCatalogVersionStore
{
    Task<QuoteCatalogStamp> GetAsync(CancellationToken cancellationToken = default);

    Task SetAsync(QuoteCatalogStamp stamp, CancellationToken cancellationToken = default);
}

public readonly record struct QuoteCatalogStamp(int Version, string? Language);
