# identity — coder summary

**Version:** v8. Stage 7 (decisions 70, 74, 75, 76) with the v7 review's fixes.

## What this is
Every app's type list and module registry are layers over those of what the app is made from. A kind an app adds to a
shared type, or an action it adds to a shared module, goes into the app's own layer of that type or module. The shared
one is never written. Before, such an addition was written onto the code (the root) or refused (a sub app:
`TypesShared`, `ModuleShared`).

## What was done
- **Types**
  - `type.list.Own(name)` is the one locked addition (decision 75). It makes a layer type on the first ask, recorded in
    the names, with no row added.
  - The internal `Types` walk resolves each row through `Named`. It returns the rows as they are while no list in the
    chain holds a layer.
  - A layer's empty kind reads its kinds and format through to the one under.
  - `Add(kinds)` refuses a kind born below. Enlist makes each kind on `Own`, and choice sets through an internal
    `set.For(clr, choice)`.
  - `Hold`, `Holds` and `_origin` are gone.
- **Modules** (`module/this.cs`)
  - A layer is a name, not a row. The registry's `_named` holds every module it made, and `_under` is the registry under
    it.
  - `Named` reads its own names, then the under's. `Modules` resolves each row through `Named`. `Of` makes a layer when
    the under holds the name. `Drop` takes a layer out of the names.
  - A layer module reads its actions through to the one under.
  - `%!app.module.list%` holds one row per name.
- **Coverage** (`test/Coverage.cs`): takes the registry and walks `Modules`.
- **Formal reader**: kept on the registry. It asks `Named`; walking the list's rows would miss a layer's actions.
- **origin**: `Hold` and `Register` gone; `Remove` stays.
- **Tests**
  - `PLang.Tests/Runtime/App/SubApp/LayerTests.cs` (11), including a birth byte pin and a held-memory pin, each proven
    red by mutation.
  - `GoalCoverageTests.ASubAppsLayerModule_ListsItsActionsOnce`, proven red by mutation.
  - The old refusal pins are rewritten as layer tests.

## v7 review → v8
- 1: the module layer was a row. It is now a name, the same shape as the type side.
- 2: the family set reads `Types`, but the test stays red. Family sets are enlisted once, on the code's choice, over the
  code's list, so a sub app's plugin kind on `size` is never offered. The test is kept at
  `v8/APluginKindOnASharedType_IsOfferedInItsFamily.cs.txt`. Open.
- 3: `Own("choice")` is no longer a bare call: Enlist passes it to the internal `For(clr, choice)`. The public `For`
  asks `types["choice"]`. `For` is also the naming path, so making it call `Own` would make a layer on every naming of a
  `choice<T>`.
- 4 and 5: the fast path, `Modules` without allocation, and `Count`.

```csharp
// before: a layer was a row; Named answered by order
internal @this? Named(string name) => list.Items().LastOrDefault(m => m.Name == name);
// after: a layer is a name; own first, then the registry under
internal @this? Named(string name) { var root = Root; return root._named.GetValueOrDefault(name) ?? root._under?.Named(name); }
```

## Open
- Finding 2 (above): should a family set answer each app's kinds?
- `test/plan/identity/start.goal` Stage7's comments; `test/plan/fast-apps/start.goal` :35 and :42.
