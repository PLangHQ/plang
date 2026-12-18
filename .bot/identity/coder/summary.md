# identity — coder summary

**Version:** v9. Stage 3 (decisions 14, 50–54, 106): the root app and `app.start`. Stage 7 (with 105) closed before it.

## What this is
The command line no longer makes the requested app itself:
1. The Executor makes a **root app** at `/`, its stores in the user's app data folder, which owns the terminal.
2. It runs the `app.start` action as the root's user.
3. That action makes the app in the folder the line starts in as a **sub app**, applies the line's settings, modes and
   variables, and runs its goal.

The same action is what a step writes (`- run app '/myapp', goal=Start, name="x"`).

Every app has one birth method, `(path.file folder, origin)`, and its disk is born from paths `(folder, store)`. A sub
app's actors take their maker's channels.

## What was done (commits, oldest first)
- db600fc14: tests make apps through `Parent.App(folder)` and `Root.App(folder)` (mechanical).
- 356cf672d, e68a53607 (105): `%!app.type.list%` and `%!app.module.list%` show the app's own layers, by index too.
- 743a59dec (50, 53, 54): one internal constructor. `origin.Filesystem(file)`, `origin.code(wiring, store)`,
  `filesystem(file folder, file store)` with `Location`, the covariant `file.Combine`, and stores opened in
  `filesystem.store`.
- 0bca023df (51): a channel list is born over its maker actor's (`Get`, `Contains` and the enumeration read through;
  a lookup by class is its own only). The actor origin's `Console` is false.
- 5280bc161 (14, 52, 106):
  - `app.start` (`PLang/app/module/start.cs`), with module `app` in the registry;
  - the Executor's root;
  - `app/start/` removed;
  - teaching in `os/system/modules/app/`;
  - `PLang.Tests/Shared/Line.cs`;
  - the decider fixture and surface golden re-pinned.

## Open
- `Path` is `data<path>`: `data<T>` needs `ICreate`, which `path.file` isn't. A folder that is no file path is refused
  (`NotAFolder`).
- `start.Modes` is a static readonly table. The parsing helpers moved from `app/start` stay private statics.
- The root at `/` opens its settings store in `~/.local/share/plang/setting` on each run.
- Flakes seen: `Kill_EndsTheWholeGroup` (a `/proc` race) and `Q2b_AUsersFirstTouch…` (green on rerun).
- plang tests for `- run app` need a build with the llm; not written yet.

```csharp
// Executor: the root runs the line as an action
var start = new global::app.module.start(folder, args, context);
return await new global::app.goal.step.action.composed.@this(start, context).Start(context);
```
