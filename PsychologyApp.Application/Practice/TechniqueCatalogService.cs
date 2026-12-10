using PsychologyApp.Application.Abstractions.Integration;
using PsychologyApp.Application.Common;
using PsychologyApp.Application.Models.Practice;
using PsychologyApp.Application.Practice.Catalog;
using PsychologyApp.Domain.Practice;

namespace PsychologyApp.Application.Practice;

public sealed class TechniqueCatalogService(ITechniqueCatalogProvider provider) : ITechniqueCatalogService
{
    // Retained definitions remain addressable by ID for old sessions and backups, but are not offered as new practices.
    private static readonly HashSet<TechniqueId> ArchivedFromDiscovery =
    [
        TechniqueId.Spin,
        TechniqueId.Hack,
        TechniqueId.Experience,
        TechniqueId.Copied,
        TechniqueId.Comparison,
        TechniqueId.Polarity,
        TechniqueId.Paper,
        TechniqueId.Future,
        TechniqueId.Resize,
        TechniqueId.Check,
        TechniqueId.Anchor
    ];

    private readonly SemaphoreSlim _indexGate = new(1, 1);
    private readonly Lock _indexSync = new();
    private IReadOnlyDictionary<TechniqueId, BuiltInTechniqueDefinition>? _byId;
    private int _indexGeneration;

    public async Task<IReadOnlyList<BuiltInTechniqueDefinition>> GetAllAsync(CancellationToken cancellationToken = default) =>
        (await EnsureIndexAsync(cancellationToken).ConfigureAwait(false)).Values.ToList();

    public async Task<BuiltInTechniqueDefinition> GetAsync(
        TechniqueId techniqueId,
        CancellationToken cancellationToken = default) =>
        (await EnsureIndexAsync(cancellationToken).ConfigureAwait(false))[techniqueId];

    public async Task<IReadOnlyList<TechniqueListEntry>> GetBuiltInListEntriesAsync(
        CancellationToken cancellationToken = default) =>
        BuildListEntries(await EnsureIndexAsync(cancellationToken).ConfigureAwait(false));

    public void Invalidate()
    {
        lock (_indexSync)
        {
            if (provider is CachedTechniqueCatalogProvider cached)
            {
                cached.Invalidate();
            }

            _indexGeneration++;
            _byId = null;
        }
    }

    private async Task<IReadOnlyDictionary<TechniqueId, BuiltInTechniqueDefinition>> EnsureIndexAsync(
        CancellationToken cancellationToken)
    {
        lock (_indexSync)
        {
            if (_byId is not null)
            {
                return _byId;
            }
        }

        await _indexGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            int generation;
            lock (_indexSync)
            {
                if (_byId is not null)
                {
                    return _byId;
                }

                generation = _indexGeneration;
            }

            IReadOnlyList<BuiltInTechniqueDefinition> loaded =
                await provider.LoadAllAsync(cancellationToken).ConfigureAwait(false);
            TechniqueId[] techniqueIds = Enum.GetValues<TechniqueId>();
            if (loaded.Count != techniqueIds.Length)
            {
                throw new InvalidOperationException(
                    $"The technique catalog provider returned {loaded.Count} definitions; expected {techniqueIds.Length}.");
            }

            var byId = techniqueIds
                .Zip(loaded)
                .ToDictionary(pair => pair.First, pair => pair.Second);
            lock (_indexSync)
            {
                if (generation == _indexGeneration)
                {
                    _byId = byId;
                }
            }

            return byId;
        }
        finally
        {
            _indexGate.Release();
        }
    }

    private static IReadOnlyList<TechniqueListEntry> BuildListEntries(
        IReadOnlyDictionary<TechniqueId, BuiltInTechniqueDefinition> byId) =>
        Enum.GetValues<TechniqueId>()
            .Where(id => !ArchivedFromDiscovery.Contains(id))
            .Select(id =>
            {
                BuiltInTechniqueDefinition definition = byId[id];
                return new TechniqueListEntry(
                    id,
                    definition.ListNumber,
                    definition.ListDate,
                    definition.ListTitle,
                    definition.ListSubtitle,
                    definition.Theme,
                    definition.Author,
                    definition.ListDurationMinutes,
                    definition.ListIcon);
            })
            .ToList();
}

public sealed class CachedTechniqueCatalogProvider(
    ITechniqueCatalogProvider innerProvider,
    Func<string>? languageKeyProvider = null) : ITechniqueCatalogProvider
{
    private readonly ContentLoadCache<BuiltInTechniqueDefinition> _cache = new();

    public async Task<IReadOnlyList<BuiltInTechniqueDefinition>> LoadAllAsync(CancellationToken cancellationToken = default) =>
        await _cache.GetOrLoadAsync(
            async ct => (await innerProvider.LoadAllAsync(ct).ConfigureAwait(false)).ToList(),
            languageKeyProvider,
            cancellationToken).ConfigureAwait(false);

    public void Invalidate() => _cache.Invalidate();
}
