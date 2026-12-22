# codeanalyzer v68 — 12e4df525 (sqlite store's own pool) + 2c506a078 (bench build), merged 3a9e9cc44

Verdict: **NEEDS WORK** — the code is right, the pins don't pin it (three mutations survive); one stale comment. Bench times still **owed** (load 12–15 the whole session).

## Sweeps (the flake family)
Three forced full sweeps (`./dev.sh test --force`, load 15.0–15.5): Modules 1 red (the baseline `ATeachingFileThatCantBeRead…`), Types/Wire/Data/Generator/Runtime green, every time. **No `SettingsError`/NRE recurrence** (before: 5 identity tests red in one of two sweeps at load 23). `SharedFolderTests` ×3 green alone. 15 sweeps are not a proof, but it is the same load the flake reproduced under.

## Check 1 — a disposed store releases only its own handles; the move pin
- By reading: the pool key is the connection string; the string now holds `?store=<guid>` (`UriBuilder` + the string builder), so a store's pool is its own; `Dispose` clears `ClearPool(new SqliteConnection(opened.Result))` = its own string. Memory stores keep a shared cache named by `_name`, and a memory store's sentinel is closed in `Dispose`. Right.
- By test: **the pins pass with the fix undone.** Announced mutations, each reverted, tree clean:
  1. `Dispose`: `ClearPool(own)` → `ClearAllPools()` (the drain the coder says caused the NRE): `SharedFolderTests` **green**.
  2. connection string without `?store=` (pool shared again): **green**.
  3. file stores `Cache = Shared` again: **green**.
  `AnAppLetGo_ReleasesItsOwnHandles…` counts handles only once *every* app is gone (the comment says why: a shared cache held one handle), so it cannot tell a drain from a release; "the other app goes on working" is true under a drain too (a cleared pool reopens). `TwoAppsOverOneFolder_WorkAtOnce` is a load race: green at idle with the old code too. The move pin (`Directory.Move` after all are gone, `Handles == 0`) passes — and would with mutation 1/2.
  A pin that guards each claim: (a) release own only — with `other` holding connections, count handles **before and after** `app` is disposed; with `ClearAllPools` the count of `other`'s drops, with `ClearPool(own)` it is unchanged (and with its name dropped, `app`'s dispose would close `other`'s). (b) own pool — two stores, `?store=` names differ, assert their pools are two (handles = sum). (c) private cache — a read in one store while another holds a write transaction answers (a shared cache fails it with a table lock). The flake itself is unreproducible alone, so the pin has to be on the mechanism, not the symptom.
- **Stale comment** `SharedFolderTests.cs:110-113`: "The stores on one file share SQLite's cache, which holds one handle for them all, so the handles are counted only once all are gone" — the cache is private now; the reason for counting only at the end no longer holds, and the pin could count at every step.

## Check 2 — anything left that drains a shared pool or relies on a shared cache
`grep` over PLang, PlangConsole, Tools, PLang.Tests: **no `ClearAllPools`**, one `ClearPool` (the store's own, `sqlite/this.cs:368`), `SqliteCacheMode` only in the store (`Shared` for memory `:94`, `Private` for files `:129`). The four test files that open SQLite directly (`OwnRowSignatureTests`, `AnUnreadableSettingRowIsNamedLoudlyTests`, `DataSourceTests`) use `Pooling=False` connections: no pool, no drain. Nothing relies on the shared file cache. (`datasource` module opens through the store, not its own connection.)

## First check (five tests) on the touched lines
- `Open()` builds the store's own connection string from its own name (T1: the store's data, T3: only a change to the store changes it): right owner. The URI built with `Uri`/`UriBuilder` is the one place a path becomes a URI: right.
- `Wal`: `PRAGMA journal_mode;` read then set only when not WAL: two statements where one would do for a fresh file; fine. Two stores on a new file both seeing "not wal" can both set it (the first creation race): `TwoAppsOverOneFolder` starts all five at once on a new folder, so it is exercised.
- `Dispose`: `new SqliteConnection(opened.Result)` is made only to name the pool and never disposed (IDISP004): `using`.
- Pattern 11: the connection string is made at the first ask (`Opened()`), memoized; good. Pattern 12: one `Dispose`, one pool name; no second answer.
- `2c506a078`: the one added argument, as `Executor` passes it; the comment says "from a line of no words (a run)" (a present fact). Bench builds: confirmed (`bytes.sh` earlier ran off the same line).

## Owed
Bench times under load < 3 (v67's, on identity's new tip and on `identity-immutable`'s): not run — the 1-minute load was 5 at best, 12–15 now. I will run them when it drops; a row on a loaded machine would be noise by the record's own rule.
