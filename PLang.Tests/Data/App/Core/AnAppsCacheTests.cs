using app.goal.step;

namespace PLang.Tests.App.Core;

/// <summary>
/// An app's cache holds what it is given until it expires, and no longer: it registers nothing with the runtime's
/// tracing (an EventSource per cache is a provider the runtime's finalizer frees again), an entry — an arrival's nonce —
/// is never gone before its expiry however much else it holds.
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
        var before = System.Diagnostics.Tracing.EventSource.GetSources().Select(source => source.Name).ToHashSet();

        using (var cache = new global::app.module.cache.Memory())
        {
            await cache.SetAsync("a", app.Ok("value"), For(60_000));
            await cache.GetAsync("a");
            await cache.TryAddAsync("nonce:1", app.Ok(true), For(60_000));
            await cache.RemoveAsync("a");
        }

        var added = System.Diagnostics.Tracing.EventSource.GetSources().Select(source => source.Name).Where(name => !before.Contains(name)).ToList();
        await Assert.That(added).IsEmpty();
    }

    // a nonce is held to its expiry: thousands of other entries, expired and read past, never take it early
    [Test]
    public async Task ANonce_HeldToItsExpiry_IsNeverGoneEarly()
    {
        using var cache = new global::app.module.cache.Memory();
        await Assert.That(await cache.TryAddAsync("nonce:held", app.Ok(true), For(8_000))).IsTrue();

        for (var i = 0; i < 20_000; i++) await cache.SetAsync($"other:{i}", app.Ok(i), For(1));
        await Task.Delay(1_000);
        await cache.GetAsync("other:0");

        await Assert.That(await cache.TryAddAsync("nonce:held", app.Ok(true), For(8_000))).IsFalse();
        await Task.Delay(9_000);
        await Assert.That(await cache.TryAddAsync("nonce:held", app.Ok(true), For(8_000))).IsTrue();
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
}
