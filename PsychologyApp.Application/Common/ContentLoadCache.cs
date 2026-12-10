namespace PsychologyApp.Application.Common;

internal sealed class ContentLoadCache<T>
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly object _sync = new();
    private IReadOnlyList<T>? _cache;
    private string? _scopeKey;
    private int _generation;

    public async Task<IReadOnlyList<T>> GetOrLoadAsync(
        Func<CancellationToken, Task<IReadOnlyList<T>>> loader,
        Func<string?>? scopeKeyProvider = null,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            string? scopeKey = scopeKeyProvider?.Invoke();
            int generation;
            lock (_sync)
            {
                if (_cache is not null && string.Equals(_scopeKey, scopeKey, StringComparison.OrdinalIgnoreCase))
                {
                    return _cache;
                }

                generation = _generation;
            }

            IReadOnlyList<T> loaded = await loader(cancellationToken).ConfigureAwait(false);
            string? currentScope = scopeKeyProvider?.Invoke();
            lock (_sync)
            {
                if (generation == _generation && string.Equals(scopeKey, currentScope, StringComparison.OrdinalIgnoreCase))
                {
                    _cache = loaded;
                    _scopeKey = scopeKey;
                }
            }

            return loaded;
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Invalidate()
    {
        lock (_sync)
        {
            _generation++;
            _cache = null;
            _scopeKey = null;
        }
    }
}
