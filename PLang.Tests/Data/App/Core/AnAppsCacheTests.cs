using app.goal.step;

namespace PLang.Tests.App.Core;

/// <summary>
/// An app's cache holds what it is given until it expires, and no longer: it registers nothing with the runtime's
/// tracing (an EventSource per cache is a provider the runtime's finalizer frees again), an entry — an arrival's nonce —
/// is never gone before its expiry however much else it holds, and expired entries are let go by its scan.
/// </summary>
[NotInParallel]
public class AnAppsCacheTests : System.IAsyncDisposable
{
    private readonly global::app.@this app = global::PLang.Tests.Parent.App("/tmp/AnAppsCacheTests-" + System.Guid.NewGuid().ToString("N")[..6]).Testing();
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await app.DisposeAsync();

    private static CacheSettings For(long ms) => new() { DurationMs = ms, Sliding = false };

    [Test]
    public async Task AnAppsCache_MadeUsedAndDisposed_AddsNoEventSource()
    {
        var before = System.Diagnostics.Tracing.EventSource.GetSources().Count();

        using (var cache = new global::app.module.cache.Memory())
        {
            await cache.SetAsync("a", app.Ok("value"), For(60_000));
            await cache.GetAsync("a");
            await cache.TryAddAsync("nonce:1", app.Ok(true), For(60_000));
            await cache.RemoveAsync("a");
        }

        var after = System.Diagnostics.Tracing.EventSource.GetSources().ToList();
        await Assert.That(after.Count).IsEqualTo(before);
        await Assert.That(after.Any(source => source.Name.StartsWith("System.Runtime.Caching"))).IsFalse();
    }

    // a nonce is held to its expiry: thousands of other entries and the scans they start never take it early
    [Test]
    public async Task ANonce_HeldToItsExpiry_IsNeverGoneEarly()
    {
        using var cache = new global::app.module.cache.Memory();
        await Assert.That(await cache.TryAddAsync("nonce:held", app.Ok(true), For(4_000))).IsTrue();

        for (var i = 0; i < 20_000; i++) await cache.SetAsync($"other:{i}", app.Ok(i), For(1));
        await Task.Delay(1_500);
        await cache.GetAsync("other:0");
        await Task.Delay(300);

        await Assert.That(await cache.TryAddAsync("nonce:held", app.Ok(true), For(4_000))).IsFalse();
        await Task.Delay(3_000);
        await Assert.That(await cache.TryAddAsync("nonce:held", app.Ok(true), For(4_000))).IsTrue();
    }

    // a cache gone with its app takes no arrival as new, and answers a miss
    [Test]
    public async Task AnAppsCache_Disposed_RefusesAnAdd_AndMisses()
    {
        var cache = new global::app.module.cache.Memory();
        cache.Dispose();

        await Assert.That(await cache.TryAddAsync("nonce:late", app.Ok(true), For(60_000))).IsFalse();
        await Assert.That(await cache.GetAsync("nonce:late")).IsNull();
    }

    // 3,000 expired entries of 10 KB each are let go by the cache's scan: kept, they would hold ~30 MB; swept, nothing —
    // the bound is halfway
    [Test]
    public async Task ExpiredEntries_AfterTheScan_AreLetGo()
    {
        using var cache = new global::app.module.cache.Memory();
        var baseline = System.GC.GetTotalMemory(forceFullCollection: true);

        for (var i = 0; i < 3_000; i++) await cache.SetAsync($"entry:{i}", app.Ok(new byte[10_240]), For(100));
        await Task.Delay(1_200);
        await cache.GetAsync("start-the-scan");
        await Task.Delay(500);

        var held = System.GC.GetTotalMemory(forceFullCollection: true) - baseline;
        await Assert.That(held).IsLessThan(15_000_000);
    }
}
