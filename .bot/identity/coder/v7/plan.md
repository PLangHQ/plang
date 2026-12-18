# v7 — stage 7: an app owns the kinds and actions it adds (decisions 70, 74, 75, 76)

Contract: `.bot/identity/architect/plan/start.md` stage 7; decisions 70, 74–76; the architect's go with 4a–4e
(`.bot/identity/architect/reviews/stage7-trace-architect.md`).

1. First commit: the v15 nit, `data.EnumerateItems`' temporary comment names its backlog entry.
2. Tests first (`PLang.Tests/Runtime/App/SubApp/LayerTests.cs`), red with `Own` as a plain select (no layer).
3. Type side:
   - `type.list.Own(name)` (75, the only locked addition). It records a layer type in `_named`/`_classed` and adds no row.
   - The private walk `Types` resolves each row through `Named`. Find, HasKind, Held, Add's and PlangName's walks go through it.
   - `type(under, types)` and `kind.empty(owner, under)` are internal. A layer's kinds are its own, then the ones under
     that its own don't shadow by name. Its format is its own, else the one under.
   - `Add(kinds)` throws on a kind born on a type below. Enlist makes every kind on `Own`. Guard compares owners by
     Equals. `Hold`, `Holds` and `_origin` go.
4. Module side:
   - A module has a private `_under`. Its indexer reads its own actions, then the ones under; `Actions` is the walk.
   - `Of` makes the layer on the first add. `Named` takes the last of a name, which is the nearest.
   - `Modules` is the walk of names; Get, `this[clr]` and pick go through it.
   - The formal reader takes the registry and asks `Named`.
5. origin: `Hold` and `Register` leave the interface, code.cs and actor.cs. `Remove` stays.
6. Rewrite the refusal pins. Move the root tests' kinds onto `Own`. Byte pin and held-memory pin, each proven red by an
   announced mutation.
7. Run the gate, commit, push, and reply.
