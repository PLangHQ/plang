# identity: coder summary

**Version:** v3 (stage 2). Stage 1 passed review at 29eed1f55.

## What this is
Each app's key is in the store of the folder the app sits on (decision 49), with one answer: the identity code's
`Default`, read from that folder's `.data`.
- A sub app in its own folder has its own identity.
- A sub app on its maker's folder opens the maker's `.data`, so it is the maker's identity.
- A testing app's store is in memory, so a sub app of a testing maker has its own.

The `origin.Identity` fallback, a sub app signing with its maker's key, is gone.

## What was done
- **`origin.Identity` removed:** from `PLang/app/origin/this.cs`, `origin/code.cs` and `actor/this.cs`.
  `Default.First` reads only the app's own store.
- **`snapshot/resume.cs`:** the maker comment is gone, and so is the separate signer-equals-`Default` check (the list
  check holds the default).
- **Decision 79:**
  - `Identity.Take(made)`, in `module/identity/type/identity.cs`, takes a made identity's facts and key and marks it
    loaded. `From` copies through it.
  - `Default.Take` calls it before keeping the key and saving the rows, replacing the handoff
    `System.Identity = identity`.
  - A failed save sets `System.Identity = null` and answers the save's error.
- **`Identity.Load`:** the first load is set atomically (CompareExchange; only the winner starts `From`), so a later
  first ask can't replace what `Take` marked loaded.
- **`Default.Key` fix:** stage 1 read the key row with `Peek() is text`. A row read from disk is an undecoded wire
  value, so a restart, or a sub app on its maker's folder, answered `NoPrivateKey`. It now reads
  `row.Value<text>()`.
- **Tests rewritten for 49:**
  - `SubAppFullPassProbeTests`: the D49 tests, plus the export and create tests.
  - `SameRootSubAppProbeTests` Q1d.
  - `SubNoneSnapshotProbeTests` (`SnapshotNotTheApps`).
  - `ChildSystemTests`: now on the real identity code; the `TestIdentity` fake gives every app one identity.
  - `Shared/Parent.cs` doc.
- **New tests:**
  - `D49_ASubInItsOwnFolder_HasItsOwnMyIdentity_ItsKeyInItsOwnData` (stage 2's test).
  - `D49_AnAppMadeAgainOnItsFolder_ReadsItsKeyFromItsData`.
  - `IdentityErrorPathTests.AFreshApp_FirstSaveFails_…`.
  - `IdentityErrorPathTests.AFreshApp_TwoParallelFirstAsks_…`.

Next: the codeanalyzer reviews stage 2. Then stage 7.

## Code example
```csharp
// Default.cs: a first run's identity is held before its row is signed and saved
system.Identity!.Take(identity);
var result = await Keep(context, identity);
if (result.Success) result = await Store(context, setting, [identity], Archived(setting, context));
if (result.Success) return context.Ok<Identity>(identity);
system.Identity = null;
return context.Error<Identity>(result.Error!);
```
