# codeanalyzer v26 — 5097f8631 (merged cbdd802ef): a layer resolves its under at each read; v25 notes

Verdict: **PASS**. Sweep: Modules baseline red only; Runtime one load flake (`Q2b_AUsersFirstTouchIsACopyFromTheOs…`, green in earlier runs); `plang --test` 324 / 323 / 0 / 1 skipped (load 22).

## Is `Below` a second door beside `Named`?
No: `Named(name) = _named ?? Below(name)` (`type/list/Registry.cs:123`): `Below` is Named's one step into the lists under, and Named is the own-then-below composition; the layer asks only the below half (its own is the layer). One walk, named. Keep `Below` internal; it is the only thing a layer asks of the list.

## Hot reads?
- Type layer (`kind.empty`): `Under` → `types.Below(Name)` per read of `Held`, `this[name]`, `Format`: a cached `Chunks<>` array (no per-read allocation) × one immutable-dict lookup per list under (depth of the app chain). A root type has `_layer` null: nothing. Only a sub app's layered type pays, per kind lookup / format ask. Cheap, but it sits on a value's format path in a sub app; the bench's sub-request row is what says.
- Module layer: `Under => root._under?.Named(Name)`: one lookup per read-through (`this[actionName]` on a layered module, `Actions`, the property indexer). In a step's path a sub app's action dispatch to a layered module pays one lookup; the code's own modules: `root._under` null, nothing.
- Allocation at birth: every module (not only layers) now makes `new(root.property.Type, () => Under?.property)`, a closure per module (about 50 modules at a root's birth). Root birth bytes is the number to watch in the bench; if it moves, make the Func only when `_root._under` is non-null.

## The rest
- `_isRow` as a birth fact: right (a layer born over one has no row whatever the maker adds later); `Drop` removes the row by it.
- Property list: one constructor, each member one body, `Count` gone (its one caller, `attachment.HasProperty`, asks `IsTruthy`); `IsTruthy` now walks under, so `HasProperty` is true for a layer whose under holds properties: intended.
- `ModuleShared` names the app by `App.Name(context)`: the host path is gone.
- Pins red before: `ASubAppsLayers_SeeWhatItsMakerAddsLater`, `AModulesLayer_SeesItsMakersLaterLayer`, `Debug_TheEventList_ReadBeforeAnyStep_HoldsTheDebuggersEvents` (my v25 question: green, so `%!app.event.list%` reaches `Loaded()`).
- Pass 2: `Under` doc "(a layer that registry made later included)" is a present fact, fine.
