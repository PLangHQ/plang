# codeanalyzer v78 — 0be6e65c7: the app's cache on Microsoft.Extensions.Caching.Memory

Verdict: **NEEDS WORK** (small): the 1 s production scan is a test's value; a reserved-prefix hole in the shared key space (pre-existing, file touched). The segfault fix itself holds.

Measured with a standalone probe (scratchpad, own project over the same package 10.0.16, niced; machine load 9–28 so the CPU figures carry that noise; the tree was not touched: the bench agent holds it).

## 1. `ExpirationScanFrequency = 1 s`
- Expiry is exact at the read: a 100 ms entry under the *default* 1-minute scan reads back as a miss after 300 ms, and is gone from `Count`. A nonce's "held until its expiry, no longer" does not depend on the scan. The scan only frees memory.
- Cost of a scan (process CPU over 10 s with one read each 20 ms, minus the no-scan run at 60 s): 100,000 live entries ≈ 37 ms CPU per scan; 1,000,000 ≈ 364 ms. Linear, ~0.37 µs per entry, and the scan runs as a pool task started by the next use. At 1 s that is ~3.7 % of one core for a cache of 100k nonces (a third of a core at 1M), against 0.06 % at the default. Allocation per scan is nil (<0.01 MB).
- So: a production value chosen for a test. Nothing in production needs the memory freed within a second of expiry (the answer is exact either way). Keep the default; the scan pin reaches a faster scan through a real door or goes. A real door, if the app wants one: a cache setting (`cache.setting.scan`), read at the cache's birth. A constructor parameter used only by the test is the test-only member the branch rules forbid.

## 2. `TryAdd`'s lock
- The only caller of `TryAddAsync` is the nonce check (`signature/this.cs:146`); it is under `_adding`.
- `SetAsync` and `RemoveAsync` take no lock: a `Set`/`Remove` of the same key between `TryAdd`'s check and add changes what TryAdd decided on. No nonce path calls them.
- **But the key space is shared** (finding, pre-existing, the file is touched so the boy scout applies): `on.cache` stores under a key the *step* names (`Key="…%x%…"`, a template) through `Cache.SetAsync` on the same app cache. A key `nonce:<n>` set with a 1 ms duration overwrites the nonce's entry (a Set), which then expires at once; the arrival can be replayed. Reachable when a program takes the whole cache key from an input (a request value). Fix at the owner: the nonce lives in its own memory (the nonce's own store, or a reserved key kind), or the user's keys are prefixed by the on.cache clause; never a convention of "nonce:" in a shared dictionary.

## 3. The nonce pin
It fails if an entry is lost early by compaction, a size limit, a wrong expiry or a Set over it (the final `TryAdd` asserts false at ≈1.8 s into a 4 s hold, true at ≈4.8 s). With no `SizeLimit`, the library has no other early eviction, so the pin guards regressions (a limit, compaction, an expiry from the wrong clock), not today's code. Not mutation-run: the working tree is held by the bench agent; I can do it after it finishes (Compact(1.0) at every 1,000th Set; a 1 ms nonce expiry; both expected red). Flake note: the margins are 2.2 s (false assertion) and 0.8 s (true assertion); on a loaded machine a slow 20,000-entry loop or delay overshoot eats the first; widen the hold to ≥ 8 s or time it from the add.

## 4. The package's per-instance footprint
Probe, a cache made, scanned and disposed: EventSources before 3, after 6, the new ones `System.Buffers.ArrayPoolEventSource`, `System.Threading.Tasks.TplEventSource`, `System.Diagnostics.Eventing.FrameworkEventSource`: the runtime's process-wide singletons the scan's `Task` and the arrays touch, none named for the cache, none per instance. A `MeterListener` sees only `System.Runtime/*` instruments (the runtime's own), none from the cache. Threads: +5 pool workers during the scan, still there after dispose (the pool's, they decay on their own); no timer thread of the cache's own.
The pin `…MadeUsedAndDisposed_AddsNoEventSource` compares counts, so it passes here only because those singletons already exist in the test process; it would stay green if a cache made one of its own after the process has seen Tpl/ArrayPool. Compare names instead of counts (no source named for the cache).

## Findings by pattern
1. Test value in production (1 s scan): reads as a flag/option chosen for a test; fix at the door or drop the pin.
2. Shared key space: stored twice / second answer (a nonce and a user's cache entry in one dictionary): pre-existing, security-adjacent; owner is a nonce's own store.
3. Pin quality: the EventSource pin counts, the nonce pin has thin time margins.
4. `Set`/`Remove` outside the lock is fine today only because nothing else shares the keys, which finding 2 says is not so.

## Bench
Held memory of the request app after 3,000 requests on this tip is part of the full bench the bench agent is running; whether its identity tip includes 0be6e65c7 is in its report (v77).
