# identity — coder summary

**Version:** v10. Decisions 107, 109 and 110: the command line sets the app by its own paths. One generic rule, no per-mode code.

## What this is
Before, the command line read its flags into a list of settings and modes and kept per-mode code: `Mode`, `IMode`, `goalFile` and a seeded `%path%`. Now each `--path=value` is written on the app through the same door a `set` step uses (`%!app.<path>%`):
- `--x` alone names an object, so it means `--x.enabled=true`.
- `--x` alone on a bool means `--x=true`.
The member's type decides which.

`app.debug`, `app.build` and `app.test` are null on a plain run. The first write on one makes it, through the write-in door. A made one is on (`enabled` true) until `--x.enabled=false`.

`app.Mode` is the one answer:
- Build when `build?.enabled`;
- Test when `test?.enabled` or the app's maker is testing;
- else Run.

`app.Start(goal)`:
- building, it runs the build;
- testing, it runs `/system/test.goal`, handed the goal named as `%path%`;
- else it runs the goal named, or Start.

Module settings live at `app.module.<name>.setting`. On the command line they are `--module.<name>.setting…`. `%!llm.setting%` still reads them, because the root falls back to the module. Debug and build keep `--debug.setting…` and `--build.setting…`; their rows are kept under `app.module.debug.setting` and `app.module.build.setting`.

## What was done
- `PLang/app/module/start.cs`: `Apply` writes each line path through the parser and `variable.Set`. A bool on an object member goes to `.enabled`. A refused write is `ArgumentRefused`, naming what the line said, with the path's error as its cause. `Values` and `Mode` are gone.
- `PLang/app/this.cs`:
  - `test` and `build` are null until written.
  - `Mode` reads `enabled`.
  - `Start(text? goal)` routes as above.
  - The goalFile lookup is gone.
  - New: `app.channel(context)` is the asker's actor's channels.
- `PLang/app/test/node/this.cs` (new): the testing node, with `enabled`.
- `PLang/app/module/build/this.cs` and `PLang/app/module/debug/this.cs`: each is an item with `enabled`.
- `PLang/app/type/item/this.cs`: a whole-setting write (`--test.setting={…}`) goes through `setting.Set(value)`, and the owner answers itself.
- `PLang/app/type/item/setting/this.cs`:
  - A dict is written option by option.
  - An option that holds members (debug's `length`) is kept one leaf per address. A dict option (an environment) stays a value.
  - `Paths` includes a module's `<module>.setting`.
- `PLang/app/type/item/setting/module/this.cs`: the setting's path is `app.module.<name>.setting`. The `NoOption` key became `UnknownSetting`.
- `PLang/app/actor/context/this.cs`: an actor's own context reads and writes the actor's settings, so what the line writes as the system every actor reads.
- `PLang/app/goal/step/this.Scope.cs`: the step's settings are found through `Setting.Find`, the one lookup.
- `PLang/app/module/this.cs`: a module makes its read-through closure only when it is a layer. Root birth is −13,158 B (probe: 2,226,103 B before, 2,212,945 B after). A plain birth no longer makes the test node (120 B).
- `IMode` and `actor.setting.Mode` are deleted. `app.debug` presence checks read `enabled`.
- `os/system/test.goal`: the default `%path%` is now `'/'`, the app root. A goal's `'.'` resolves against `/system/`.
- Re-pinned under 109/110: the surface golden, `WritableTests`, the PickList decider fixtures.
- Tests: the store, line and Flag addresses moved. The routing tests read `Mode` and `Line.Goal`. `.Testing()` goes through `app.Test()`.

## Open / next
- **The `plang --test` gate waits on `os/system/test.goal`'s rebuild.** The decider key's row is under the old address `llm.decider.setting`. Whoever Ingi names re-saves it at `app.module.llm.decider.setting` (never moved by the coder), then rebuilds test.goal. Until then, `plang --test` without a path discovers 0 tests; `plang --test module/math` runs (10/10).
- With Ingi: a line path that no member answers is added as an app property (`--debgu=1`).
- `doc/settings.md` still shows `--llm.setting.cache`. It needs re-running examples, which needs the builder.

## Code example
```csharp
// start.cs Apply: every line path is a write through the set door
if (value.Peek() is bool.@this && await Holds(path) is { } type && !typeof(bool.@this).IsAssignableFrom(type.ClrType))
    path += ".enabled";
var parser = new parser.@this($"%!{path}%", app.type.list);
if (parser.Whole is not { } variable) return system.Error(parser.Error[0]);
var set = await variable.Set(value, system);
```
