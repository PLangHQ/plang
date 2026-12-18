# v8 — the v7 review's fixes

1. Module layer as a name:
   - The registry gets `_named`, every module it made by name, and `_under`, the registry under it.
   - `Of` records the layer with no row. `Named` reads its own names first, then the under's. `Modules` resolves each
     row through `Named`. `Drop` takes a layer out of the names.
   - `Coverage.Text` takes the registry and walks `Modules`. Test: a sub app's coverage lists a layer module's actions
     once.
2. `type.list.Types` becomes internal, and the family set reads it. Test: a plugin kind on a shared type is offered in
   its family. This test is red, because the family set is enlisted once, on the code's list. Kept out; raised as OPEN.
3. Enlist gets an internal `set.For(clr, choice)`, whose list is the one holding `choice`. Enlist passes `Own("choice")`.
   The public `For(clr, types)` passes `types["choice"]`, so naming a `choice<T>` makes no layer.
4. `Types` returns the rows as they are while no list in the chain holds a layer.
5. `Modules` no longer allocates. `Count` reads `_action.Count` for a module that is no layer.
6. Sweep, gate, commit, reply.
