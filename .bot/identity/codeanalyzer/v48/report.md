# codeanalyzer v48 — 30ae6a356 (v47 1+3, the Landlock test fix), on a kernel that holds

Verdict: **PASS**. Full C# sweep: Modules baseline red only, Types/Wire/Data/Generator/Runtime green; `plang --test` 325/324/0/0/1 skipped. Bench still owed (load 10 here).

## The kernel
Container checked on arrival: it was on `compare-redesign`; `git checkout identity` + pull. `syscall(444, NULL, 0, 1)` = **7** (my own probe, a 4-line C program). `/sys/kernel/security/lsm` is still absent, but the syscall answers: ABI 7 ≥ 3, so `Sandbox.Unavailable()` is null.
`PermissionTests`: 23 total, **19 succeeded, 0 failed, 4 skipped**. The 4 skipped are the kernel-can't-hold pins (they skip where it *can*): `EachListAlone_WhereTheKernelCantHold_IsRefused_NeverRunFree` (Read, Write, Delete) and `AnEmptyList_WhereTheKernelCantHold_IsRefused_NeverRunFree`. The **10 formerly skipped now run and pass**: `WithFolders_WritesAndReadsOnlyWhereTheySay`, `ReadOnly_ReadsButNeverWrites`, `AnEmptyList_HoldsTheProgramToItsBase`, `UnderLoad_OnlyTheHeldProgramsAreHeld…`, `Git_InitAddCommitFetchMoveLink_WorksWithItsFolders`, `Write_NeverDeletes_DeleteDoes`, `AHeldProgram_GetsNoneOfPlangsEnvironment…`, `ReadOffAPr_TheFoldersKeepTheirPathsAndVerbs`, `OneFolderNotInAList_IsAListOfOne`, `AFolderTheAppMayNotGrant_IsRefused…`.

## What v42/v45 could only read: mutations on `Sandbox` (announced, reverted, `git status` clean)
- `Landlock.Rights(write)` also gets `Removing`: **`Write_NeverDeletes_DeleteDoes` fails** (1).
- `Rights(read)` also gets `Writing`: **`ReadOnly_ReadsButNeverWrites` fails** (1).
- `Rights(delete)` = 0: **`Git_…` and `Write_NeverDeletes_DeleteDoes` fail** (2).
- The per-verb gate (`if (allowed.Exits || !allowed.Success) return allowed;` removed): **`AFolderTheAppMayNotGrant_IsRefused…` fails** (1).
So each verb's rights, and the gate, are now observed pinned. The v42 PASS on the kernel claims stands on the pins themselves.

## Security of 30ae6a356
1. **A property layer is named by the schema table.** `Reader(name)` (OrdinalIgnoreCase) answers the layer; only `layer.Schema == WireSchemaData` is a value, any other refuses the whole Data (`PropertyInvalid`). Probe (throwaway test, reverted): `Data`/`DATA` with a signature body → `PlangDeserializeError` (the data reader refuses it); `foo`, empty, leading/trailing space, a NUL suffix → `UnknownSchema`; a numeric `@schema` → `PlangDeserializeError`; all whole-Data refusals. A duplicate `"@schema"` key (data first, then signature) reads as the data layer: the second is ignored, no signature is read, no trust: fine. The old ordinal bypass (`Signature`, `SIGNATURE`) is closed and pinned (three cases).
3. **Malformed permission:** pinned for absent/text/number: Keep answers the permission type's `CreateItemDeclined` (asserted, via the provider directly), and a row placed in the store anyway is denied (`PermissionDenied`). ✔
- **The Git pin** gives read on the origin through `_app.Give`, signed by the place's app (as production does); the canned answer channel is gone (`Sh`/`Built` lose `answer`): the gate asks no one since stage 9, so the pin tests what is. ✔

## B — your ruling
Accepted: `IsLeaf && IsFinal` stays until the bag holds only plang values; no new core member for a question that is going away. Noted for the record (not a finding).

## Bench
Owed from v47 and this diff: load is 10.3 (rule: under 3). Not run.
