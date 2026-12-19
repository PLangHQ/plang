# v13 — stage 9: a path owns its permission (decisions 126, 129)

The shape was sent to the architect before building and approved: tables `permission.exact`/`permission.glob`, Session gone. The terminal's own `permission` type is still with Ingi.

1. The module `access` becomes `permission` (`give`, `check`, `IPermission`/`Default`). The `access` type, `exact`/`glob`, `access.list` and the access type teaching go.
2. `permission` is `{identity, verbs}`, module-owned. It writes and reads itself and has no `[PlangType]` until the terminal ruling.
3. `give`: the path's Data, with the `permission` property set, signed by this app.
4. keep: one row per verb under `<verb>!<path>`. A row is refused when it has no signature of its own.
5. check: a row counts when its own signature verifies, its signer is `App(place)`'s System, the permission is for this app and allows the verb, and its path `Covers` the place.
6. `path.Covers` (internal) replaces the glob/exact covers.
7. Blocker found and ruled (option 1): a property that isn't a leaf is written as its own `@schema` layer and read back through its type.
8. Pins: the access pins are rewritten, plus another app's permission for its own place, a step's `//etc`, and the enclosing signature. A property layer round-trips.
9. Goals move to `test/plan/identity/module/permission/` and are reworded; the builder bot rebuilds them.
