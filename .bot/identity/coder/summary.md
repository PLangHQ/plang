# identity — coder summary

**Version:** v15. The stores door (G, G2, G3), path writes that run once (D2), the os-folder slice, the v91 pins, and three read-only traces. Idle: waiting on Ingi's answers to 1–5 (the os event's binding, `on.set`, 169's A/B, `[Binds]`, the Always test's store).

## What this is
An app's stores (its `.data` folder: identity keys, settings, data) must never be reachable from any other app, and must never be given through the permission module or asked for through the `PermissionDenied` event. Separately, a write through a variable's path (`set %p.name% = "x"`) that changes the value where it stands ran twice; it now runs once and still drops a signature the value no longer matches.

## What was done
- **The stores door** (b5a6c7999, 1bd9fbeb6, e937dcd8b, a9c664818, e8f538fd6)
  - `PLang/app/type/item/path/this.Authorize.cs`: right after `Standing`, `place.IsStore(context.Filesystem)` → `StoreDenied`, before os trust and before the permission module. `Standing` itself never stands for a store place (`<os>/.data` included).
  - `PLang/app/type/item/path/file/this.cs` `IsStore`: any `.data` part, case-blind. It skips the asker's root's own parts for a place under the root, and the os folder's own parts for a place in it; elsewhere every part counts. The os-folder half is unpinned: no test filesystem can name its own os (architect's ruling; "the os as the maker's word" is in the backlog).
  - `PLang/app/error/StoreDenied.cs` (new): a `PermissionDenied` (same key and status) whose `Request` answers itself, so the os event never asks. `PermissionDenied` is unsealed, with a protected constructor and a virtual `Request`.
  - `module/permission/give.cs` and `code/Default.cs` `Keep` refuse a store place.
  - Pins: `PLang.Tests/Modules/App/Modules/permission/StoreDeniedTests.cs` (11).
- **D2: a write runs once** (1b1ea5d73, 9fe4ce2b7)
  - `variable/code/Hop.cs` `Landed`: writes on the slot it is handed (dict and list `Child` already copy a stored row); an in-place write ends with its first write.
  - `variable/code/this.cs` `Rebind`: an unchanged root → `held.Carry(next); held.Changed();`, with no second `Root.Write`.
  - `data/this.cs` `Copy` keeps `IsInitialized` (a copied miss is still a miss).
  - Pins (`APathChangeTests`): `AWriteWhereTheValueStands_RunsOnce_ThroughTheRoot`, `…ThroughARow`, and `APropertyWrittenOnASignedBinding_DropsItsSignature`.
- **Traces, no change**
  - H: under `--test` the root's actors get a memory input (`Executor.cs:41`, `Mode != Test`), so an os handler's `ask user` is refused at once; the printed prompt is the stream channel writing before it reads.
  - K5 Always and Yes: a test app's store is in memory and new per app, so a second `run app '/B'` has no row and a new identity. Always can't pass and Yes passes hollow until Ingi picks a fix (a test setting keeping `.data` on disk, or a memory store named by its folder).
  - Sweep flakes (`ARunSavedInsideABoundCall…`, `Identity_IsReadByTheNextApp…`): each seen once, on an uncommitted tree; 12 runs of each suite and 3 gates on the committed tree showed neither. Rule: if either shows on a committed tree, keep its log before the next run.

## Code example
```csharp
// path/this.Authorize.cs: an app's stores, any app's, are refused before any trust or permission
if (place.Standing(verb, context.Filesystem)) return context.Ok();
if (place.IsStore(context.Filesystem)) return context.Error(new global::app.error.StoreDenied(place, verb));
```

## For v15, after review
- v87: the os clause stood `<os>/.data`, and a sibling's stores were exempted by a shared prefix. Now `Standing` is `!IsStore(...) && (...)` and the root's parts are skipped only for a place under it.
- v88: the `Landed` copy was deleted (no case needs it); the double write became `Carry` + `Changed`.
- v91: a pin for `Changed()` added; the os slice is documented as unpinned.

## Known reds
- C#: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`.
- plang: `plan/identity/module/permission/request/Always.test.goal` (waits on Ingi's store choice).

## What's left
- E waits on Ingi (`[Binds]`); Always and Yes wait on the store choice; the os event's binding, `on.set`, and 169's A/B wait on Ingi.
