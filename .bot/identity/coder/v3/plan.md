# identity stage 2: each app's key is in its folder's store (49)

## Scope (architect, after stage 1 passed review at 29eed1f55)
- `origin.Identity` leaves the origin interface, with `origin/code.cs` and `actor/this.cs` (async).
- Stage 1's stopgap goes with it: a sub app signing with its maker's key, held in memory.
- The handoff `System.Identity = identity` goes: "the System's identity makes its key and holds it before its row is
  saved (42)".
- The sub app tests are rewritten for 49:
  - SubAppFullPassProbeTests: D4, :136 and :153.
  - SameRootSubAppProbeTests:128-129.
  - SubNoneSnapshotProbeTests.
  - ChildSystemTests.
- The comment at `module/snapshot/resume.cs:63` goes.
- Stage 2's test from start.goal: a sub app in its own folder has its own %MyIdentity%, its key in its own .data.

## Approach
- `Default.First` answers only the first identity in use in the app's own store; the origin fallback is gone.
- `resume`'s own check, the signer equal to `Default`, goes. `List(...).Contains` already holds the default.
- Tests:
  - A sub on its maker's folder: a non-testing maker's .data on disk, so the same identity.
  - A sub in its own folder: its own identity, its key row in its own .data.
  - A testing sub: its own in-memory store, so its own identity.

## The handoff: resolved by decision 79 (Identity.Take)
- `Identity.Take(made)` copies the facts and the key, then sets `_load` to a completed task last. `From` copies through
  it.
- A first run calls `System.Identity!.Take(identity)` before `Keep` and `Store`.
- A failed first save sets `System.Identity = null` and answers the save's error whole.
- `Load`'s first task is now set atomically (CompareExchange; only the winner starts `From`). Without that, a later
  first ask's `From` could replace the loaded state `Take` had set, as `FirstSavesAtOnce_BothResume` showed once under
  the sweep's load.

### What the architect was asked first
Removing `System.Identity = identity` from `Default.Take` deadlocks a fresh app's first load:
1. The selected identity's `From` calls `Default`, then `Take`, then `Store`.
2. The wire signs the row with `System.Identity`, which calls `Key`, then `Load`.
3. `Load` awaits the `_load` that is still running.

I proposed to the architect an internal `Identity.Take(Identity made)`: the selected identity takes the made one's
facts and key and marks itself loaded before the row is saved. Waiting for the answer.

## Found on the way
- `Default.Key` (stage 1) read the key row with `Peek() is text`. A row read from disk is an undecoded wire value, so
  any app reading its key from a .data it didn't write in this run answered `NoPrivateKey`: a restart, or a sub app on
  its maker's folder. Fixed with `row.Value<text>()`, and pinned by `D49_AnAppMadeAgainOnItsFolder_ReadsItsKeyFromItsData`.
