# identity — coder summary

**Version:** v14. Stage 5: `/system` handles `PermissionDenied` (decisions 60–65, 114, 124, 129, 134, 135). The order is 9 (done), 5 (this), 10 (last). The C# is done; the two `/system` goals wait for stage 10.

## What this is
When the gate refuses a path, the runtime should ask the app the path is in for permission, keep what it gives, and run the failed action again, with no retry written on the user's step. A `y` counts for the run of the execution that asked, `a` for always, `n` refuses. Three pieces make that possible:
- an app-wide error event that can hold an `on.error` clause (63);
- a `request permission` door that runs the place's app's handler (60, 61);
- a place in memory for the run's `y` (135).

## What was done
- **63, the held action answers which event runs it**
  - `goal/step/action/this.cs`: NEW `internal virtual Event(item, name, when, binder, actor, sub)`, which makes a call event.
  - `goal/step/action/clause/this.cs` overrides it. The clause's handler binds on a temporary `on` of the item, and the event it bound on the asked moment is held for the binder (`event.clause.Bound`). A moment the clause doesn't answer is `ClauseNoEvent`.
  - `module/IClause.cs`: `Bind(clause, on)`, losing `action`. `on/error|cache|timeout.cs` follow.
  - `event/clause/this.cs` is born from its `on`, runs on `context.call.Current.Action`, and answers `action` (its binder) and `IsInheritable` (its `Sub`).
  - `module/on/event.cs` calls `action.Event(...)`.
- **135, `y` on the asker's context**
  - `actor/context/this.cs`: `internal Given` → `module/permission/list/this.cs`: an immutable array, `Add`, and `Items` (its own, then its parent's).
  - `Default.Keep`: a `Run` permission goes to `context.Given`. Any other goes to the store.
  - `Default.Check`: the held ones first, then the store read at each ask, one rule: `Counts(row, held)`, with `permission.Run == held`.
- **`Run`**
  - `give.Run` (`[Default(false)]`).
  - The permission type's `Run` (`[Out, Store]`, written only when true).
  - The guard: a stored `run` row counts for nothing.
- **`request`**
  - `module/permission/request.cs` → `IPermission.Request` → `Default.Request`. It finds `App(path)`'s `/system/permission/HandlePermissionDenied`; a 404 is the answer as it is.
  - It runs the handler as that app's System, in a child context, through a composed `goal.call` (identity, path whole, verb).
  - Then `Keep(answer, asker's context)`.
  - Teaching: `request.{description,examples,notes}.md`, give's `Run` note and example, the module description.
- **Verifier's view (131, brought forward)**
  - `check` carries `[Code] ISigning Signer`, and `IPermission.Check(check action)` takes the action.
  - `verify.View` (internal) is read by `Ed25519` and the test signer (`action.View ?? over.Hashed`).
  - Check verifies every row in `View.Store`.
- **The run's mode, a birth fact**
  - `module/line/this.cs` is read from words alone. Its `Mode` is Build / Test / Run; an object value ends where `Utf8JsonReader` finds it whole; `Setting(context)`/`Variable(context)` type the values later.
  - `origin.Testing` → `origin.Mode`. `origin.code(wiring, store, mode)`. An actor origin answers its app's `Mode`.
  - `app.Mode` answers its own flags, else `origin.Mode`. `app.Start` asks `build` itself.
  - `Executor` reads the line first, makes the root in its mode, and wires interactive stdin only when the root isn't Test.
- **Build and unbuilt system events**: `event/list/this.cs` passes over an unbuilt `system/event` file with a debug warning only while `context.App.Mode` is Build. A run still fails `GoalNotBuilt`.
- **Pins**:
  - `PermissionCheckTests` (+4 tests):
    - a run row in the store counts for nothing (red without the guard);
    - y counts in its execution and its child, not its parent, not a new execution, never stored;
    - held but tampered → denied; held from another signer → denied;
    - a row kept through the parent shows to the sub app.
  - `PermissionRequestTests`: no handler → 404. The full flow is `[Skip]` until stage 10.
  - `OnEventTests`: an error event holding a clause recovers and re-runs; another key passes by.
  - `SystemEventsTests`: a build passes over an unbuilt file, warned.
  - `StartTests`: the line's `Mode` is the started app's (9 cases); an object value with a `}` inside a string.
  - `SelfWritingItemsTests`: `run` in the permission's form.
- **Re-pinned**:
  - the surface, under 63 / 135 / 61: `IClause.Bind` without `action`, `give.Run`, `action permission.request`;
  - `pick_golden.json`: only the permission module's line and three examples.

## After codeanalyzer v49 (NEEDS WORK, ruled by the architect)
- **One rule for the run's mode.** The line's `Mode` no longer reads `false` by hand. It follows the app's own write (start's `Write`):
  - a mode word bare is on; a bool is whether; null is no node; an object is its members; a write under the node makes it on;
  - `node.enabled` is the bool it reads as;
  - a value the node can't be made from (number, text, list, empty) refuses the line, as the app refuses it.
  - Its json-or-text reading is the one `Typed` uses (`Unquoted` + `Token`, one `Utf8JsonReader`).
  - Pinned: 18 more line ↔ app cases, plus 7 refusals checked on both sides.
  - Found on the way: `--test.enabled=null` crashed `app.Mode` (a null `Enabled`). `Mode` now asks by pattern.
- **The build load keys on the process's line**, `context.App.origin.Line.Mode`.
  - `origin.Line` (internal): the code origin holds the line it was born from (`origin.code(wiring, store, line)`, `Mode => Line.Mode`); an actor origin answers its app's `origin.Line`, walking up as `Depth` does.
  - A root with no words has an empty line (a run). The Executor's refused line makes the root from `new line([])`.
  - A run that turns its own build on, and a sub app it makes, still fail `GoalNotBuilt` (both pinned; the sub app pin was red with `origin.Mode`). The build pin's root is made from `"--build"` (`Root.App(folder, wiring, words)`).
- **63, one birth method:** `IClause.Event(clause, item, name, when)` answers the clause's event at a moment (null where it doesn't run). `Bind` adds what `Event` answers. The clause action's override asks `Event` (no throwaway `on`).
- Stage 10 notes: `Counts`' `held` flag, `app.Start` vs `Mode` both asking `build.Enabled`, and a sub app's origin answering its maker's live mode.

## What's next (stage 10)
- `stage10/notes.md`: give and check in Out through the composed actions; `Hashed` and both signer doors go; the request pin goes green.
- The two goals in `v14/stage10/os/system/` move into `os/`, built by the builder bot, with their plang tests in `test/plan/identity/`.
- Open with Ingi: removing `app.WireDefaultConsoleChannels` (no production caller now), and the `origin` mode surface (origin isn't on the golden).

## Code example
```csharp
// on.event: the held action answers which event runs it — a call, or a clause
var @event = await Context.Actor!.@event.Add(action.Event(item, moment.Name, when.Value, __action!, Context.Actor!, sub.Value));

// Keep: a permission for the run is held by the asking execution, never stored
if (permission.Run) { context.Given.Add(given); return context.Ok(); }
```
