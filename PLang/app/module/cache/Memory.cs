using Microsoft.Extensions.Caching.Memory;

namespace app.module.cache;

/// <summary>
/// The default in-memory ICache, on Microsoft.Extensions.Caching.Memory's MemoryCache: one per app, holding Data
/// references as they are — no serialization. It has no size limit, so nothing is evicted before its expiry and nothing
/// is compacted under pressure: an entry is held until it expires (an arrival's nonce until its signature does, so no
/// replay window opens early). Expired entries are swept by the cache's own scan, at most once a second, started by the
/// next use. It makes no EventSource or Meter of its own.
/// </summary>
public sealed class Memory : ICache
{
    private readonly MemoryCache _cache = new(new MemoryCacheOptions { ExpirationScanFrequency = System.TimeSpan.FromSeconds(1) });

    // what makes a check-then-add one step: the cache has no add-if-absent of its own
    private readonly System.Threading.Lock _adding = new();

    // A cache gone with its app holds nothing: a read after it is a miss, a write or a removal does nothing, and an add
    // is refused (an arrival after its app is gone is never taken as new).

    public Task<data.@this?> GetAsync(string key, CancellationToken ct = default)
    {
        try { return Task.FromResult(_cache.Get(key) as data.@this); }
        catch (System.ObjectDisposedException) { return Task.FromResult<data.@this?>(null); }
    }

    public Task SetAsync(string key, data.@this value, CacheSettings settings, CancellationToken ct = default)
    {
        try { _cache.Set(key, value, Expiry(settings)); }
        catch (System.ObjectDisposedException) { }
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key, CancellationToken ct = default)
    {
        try { _cache.Remove(key); }
        catch (System.ObjectDisposedException) { }
        return Task.CompletedTask;
    }

    public Task<bool> TryAddAsync(string key, data.@this value, CacheSettings settings, CancellationToken ct = default)
    {
        lock (_adding)
        {
            try
            {
                if (_cache.TryGetValue(key, out _)) return Task.FromResult(false);
                _cache.Set(key, value, Expiry(settings));
                return Task.FromResult(true);
            }
            catch (System.ObjectDisposedException) { return Task.FromResult(false); }
        }
    }

    // How long an entry is held, as its settings say: from its last read (sliding), else until a moment from now
    // (absolute) — a duration of nothing is a moment already past, held for no one.
    private MemoryCacheEntryOptions Expiry(CacheSettings settings) => settings.Sliding == true && settings.DurationMs > 0
        ? new MemoryCacheEntryOptions { SlidingExpiration = System.TimeSpan.FromMilliseconds(settings.DurationMs) }
        : new MemoryCacheEntryOptions { AbsoluteExpiration = System.DateTimeOffset.UtcNow.AddMilliseconds(settings.DurationMs) };

    /// <summary>The cache let go with its app: what it holds goes with it.</summary>
    public void Dispose() => _cache.Dispose();
}
