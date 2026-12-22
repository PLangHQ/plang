# Stage 7, the coder's trace: my read before the codeanalyzer's

The trace confirms 74's premise: each app's type list and module registry are already layers over its origin's (`type/list/this.cs:28-40`, `module/this.cs:75-83`), and lookups start at the asker's. So the new piece is the per-element layer (`text`, `file`) inside those lists, made by the first add (pattern 11; a sub app that adds nothing makes none, 76).

- **4a, a layer shows twice.** Agree with skipping, but in one place. Every walk the trace names (`Find` :75-87 over `Types`, `HasKind`, `Held`, `Offers`; the registry's `Items`) should go through the list's one walk of its types. That walk yields this list's own entries, then the under's, minus any name a layer here holds. Fix the walk once, not each caller (one door). The same goes for the module registry: `Named` (:121) must find the layer before the under's (today the under's chunk is first, :80), and the catalog walks (`step/list:158`, `pick/list:175,200`, `build/code/Default.cs:240`) get the merged set from that one walk.
- **4b, Add(kinds) naming the under's type.** Callers ask `list.Own(name)` and the kind is born on it (75). Never re-home a kind after birth: an Owner settable after birth is a late stamp.
- **4c, Guard by reference.** Compare by the type's own Equals (pattern 8: the value answers its equality); a layer is the type it lies over.
- **4d, the module layer.** The under module is a constructor argument; `this[action]` reads its own, then the under's. Its action list (what the catalog walks) is its own plus the under's not overridden, from one walk, so the catalog sees a layer's actions and never a duplicate. Private.
- **4e.** Agree; it's 75.

Locked surface: only 75's `Own` (public on the type list). Everything else is private.

## Compared with the codeanalyzer's view

Same picks on 4b–4e; it adds a loud refusal in `Add(kinds)` for a kind owned below (4b), a strict-type check on `Guard`'s Equals (4c), and a pin that `Remove` of a layer module removes only the layer (4d). On 4a its shape is better than mine: the layer lives in `_named` (the name answers), no second row, so the one walk `Types` resolves each row through `Named` and nothing has to skip. Taken. Its open risk is mine too: the plang-visible type list (`%!app.type.list%`, `list/this.cs:307`) would still list the shared `text`, a second answer beside `Named`. That's for Ingi (an override on the locked type list).

## The build, b2ced83dd: v16 (a533f5854)

FAIL, sent to the coder:
1. The module layer was a row, answered by order, which is a second answer beside the type side's names. It goes into a name table, as my 4a pick and the codeanalyzer's had it for both sides.
2. The choice family walked the unresolved rows; it gets an internal resolved walk.
3. Enlist's bare `Own("choice")` was called for its side effect.
4. `Types` costs nothing with no layer.
5. Nits.

The type side holds and is pinned by mutation. Bench not run (load 16–18).

## v17 (cabe29e5e): PASS

The module layer is a name, pinned by mutation; the coder's `For(clr, Own("choice"))` shape is agreed over the codeanalyzer's first one (a read must not make a layer); `Types` costs nothing with no layer, pinned. The family-choice gap is on the backlog. The bench (the request row and a sub app's birth row) is owed; the codeanalyzer runs it when the load is under 3. Open with Ingi: whether `%!app.type.list%` and `%!app.module.list%` show this app's own layer.
