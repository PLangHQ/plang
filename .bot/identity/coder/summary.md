# identity — coder summary

**Version:** v7. Stage 7, decisions 70, 74, 75 and 76: an app owns the kinds and actions it adds. Decisions 101–104
landed before it, each in its own commit (see git log).

## What this is
Every app's type list and module registry were already layers over those of what the app is made from. But a kind added
to a type below, or an action added to a module below, was written onto the shared object (the root, through its code)
or refused (`TypesShared`, `ModuleShared`, for a sub app). After stage 3, every app the CLI starts is a sub app, so a
plugin would be refused everywhere. Now each app holds what it adds in its own layer of that type or module. The one
below is never written.

## What was done
- **Type side**
  - `type.list.Own(name)` (`type/list/Registry.cs`) is the one locked addition, re-pinned under decision 75. It answers
    this list's own type of that name. For a type of a list below, it makes a layer on the first ask: a new `type`
    recorded in the names, with no row added.
  - The private `Types` walk resolves each row through `Named`, so a layered name is met once, as its layer.
  - The layer type is `type(under, list)`, with `kind.empty(owner, under)`. Its kinds are its own, then the ones under
    that its own don't shadow by name. Its format is its own, else the one under.
  - `Add(kinds)` throws `InvalidOperationException` for a kind born on a type below. Enlist makes each kind on `Own`.
    Guard compares owners by the type's Equals.
  - `Hold`, `Holds` and the list's `_origin` are gone. The list's constructors are `()` for the code and `(under)` for a
    layer.
  - `choice.set.For` finds `choice` by name.
- **Module side** (`module/this.cs`)
  - A module holds a private `_under`. `this[action]` reads its own actions, then the ones under. `Actions` is the walk
    behind the action list, Count, Has and the catalog.
  - `Of` makes a layer on the first add. `Named` is the last of a name, which is the nearest.
  - `Modules` (internal) is each name once. Get, `this[clr]` and pick's catalog walk through it.
  - Removing a layer module removes only the layer.
  - The formal reader takes the registry (`app.module`) and asks `Named`.
- **origin:** `Hold` and `Register` left the interface, `origin/code.cs` and `actor/this.cs`. `Remove` stays.
- **Tests**
  - `PLang.Tests/Runtime/App/SubApp/LayerTests.cs`, 11 tests:
    - the sub app uses both, and its maker sees neither;
    - a layered type is walked once;
    - a sibling made after sees neither;
    - a child made after its maker loaded sees both;
    - the root holds what it adds in its own layer;
    - a sub app that adds nothing makes no layer;
    - birth bytes `< 58,500` (55,410 measured; 61,628 with both layers made at birth);
    - a kind born on a type below is refused;
    - a same-name kind replaces the one under in the layer;
    - removing a layer module removes only the layer;
    - held bytes over 200 sub apps that each load stay `< 600,000` (40,288 measured; 7,757,656 with each one held).
  - The refusal pins are rewritten as layer tests: SharedTypeListTests, SharedModuleTests, SubAppFullPassProbeTests (2),
    FormatKindTests and OriginTests.
  - Root tests now make their kinds on `Own`: SchemeRegistryTests, KindCanonicalisationTests, FileHandlerTests,
    FormatEncodeContractTests.
  - 18 test files pass `app.module` to the formal reader.
  - LibrariesTests' no-duplicates check reads `Modules`.

## Open
- `%!app.module.list%` (plang-visible) lists a module layer and the module under it, both named `variable`. A module
  layer is a row; a type layer is not. This goes with the architect's hold on `%!app.type.list%`.
- `test/plan/identity/start.goal` Stage7's comments still say "red today". They have no steps, so I left the goal
  as built.

## Code example
```csharp
// a plugin's kind on text, in a sub app: born on the sub app's own text, a layer over the maker's
sub.type.list.Add([new kind(new FormatAttribute("webpx", "image/webpx", ".webpx"), sub.type.list.Own("text"))]);
sub.module.Register("variable", "probe", typeof(Probe));   // the sub app's own variable, a layer over the maker's
// maker.type.list["text"].kind["webpx"] is null; sub.module.Named("variable")["set"] reads through
```
