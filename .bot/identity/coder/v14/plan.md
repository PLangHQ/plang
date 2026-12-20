# identity — coder v14: stage 5, `/system` handles `PermissionDenied`

Decisions: 60–65, 114, 124, 129, 134, 135, plus the architect's rulings on this session's shapes (63's `IClause.Bind`, (b) the test run's input, (2)+(i) the run's mode as the root's birth fact, (A) the line read before the root, (c)+(1) the verifier's view).

## Shape

1. **63:** the held action answers which event runs it.
   - A NEW virtual `action.Event(item, name, when, binder, actor, sub)` whose base answers a call event.
   - The clause overrides it: its handler binds on a temporary `on` of the item, and the event bound on the asked moment is held for the binder (`event.clause.Bound`).
   - `IClause.Bind(clause, on)` loses `action`. The clause event runs on `context.call.Current.Action`, the live frame's action.
   - `on.event` calls `action.Event(...)`, with no `if`.
2. **135:** `y` is held on the asker's context.
   - `context.Given` (internal) → `app.module.permission.list.@this`, made at its first ask. A child reads through its parent; a parent never sees a child's.
   - `Keep`: a `Run` permission goes to `context.Given.Add`. Any other goes to the store.
   - `Check`: the held ones first (they must say `Run`), then the stored ones (they must not), one rule: `Counts(row, held)`.
3. **`Run`** on `give` (`[Default(false)]`) and on the permission type (`[Out, Store]`, written only when true). The guard: a stored row that says `run` counts for nothing.
4. **`request`** action → `IPermission.Request`. Default's finds `App(path)`'s `/system/permission/HandlePermissionDenied`; a 404 is the answer as it is. It runs the handler as that app's System, in a child context, through a composed `goal.call` (identity, path whole, verb), then `Keep(answer, asker's context)`.
5. **(1), with 131 brought forward for the verifier:**
   - `check` carries `[Code] ISigning Signer`, and `IPermission.Check(check action)` takes the action (the `ISigning.Verify(verify)` pattern).
   - `verify.View` is internal; Check verifies every row in `View.Store`.
6. **(b) + (i) + (A):**
   - the line is read from its words alone, its `Mode` a birth fact, its values typed when `app.start` asks;
   - `origin.Testing` → `origin.Mode`; the root's `origin.code` is born with the line's mode;
   - `app.Mode` answers its own flags, else its origin's;
   - Executor wires interactive stdin only when the root isn't Test;
   - `app.Start` asks `build` itself.
7. **(2):** an unbuilt system-event file is passed over with a debug warning only while the app builds; any other run fails `GoalNotBuilt`.

## Not shipped (stage 10)

`os/system/event/PermissionDenied.goal` and `os/system/permission/HandlePermissionDenied.goal` live in `stage10/os/system/` here (see `stage10/notes.md`).

## Codeanalyzer v49 (architect's rulings)

1. The line's `Mode` follows the app's write exactly (one rule, no `false` read by hand); what the app refuses, the line refuses. The build load keys on `origin.Mode`, the birth fact.
2. 63: `IClause.Event(clause, item, name, when)` answers; `Bind` registers what it answers; the clause override asks `Event`.
