# Settings

For someone writing goals. The question this page answers: how does a program read a setting, change it, keep it, and set it from the command line?

A setting is a value that configures a part of PLang: `%!llm.setting.cache%` is whether the model's earlier answers are used, `%!build.setting.cache%` is the same for the builder. A setting's path is its owner's name and then `.setting`.

## Read

A setting reads like a variable:

```plang
Start
- write out "cache: %!llm.setting.cache%"
```

Output: `cache: use`.

## Change it for this run

```plang
- set %!llm.setting.cache% = "skip"
- write out "cache now: %!llm.setting.cache%"
```

Output: `cache now: skip`. A `set` lasts for the run. Running the goal again printed `cache: use`: nothing was kept.

## Keep it

`save` writes a setting whole as the actor's row. `remove` takes the row away:

```plang
Keep
- set %!build.setting.cache% = "skip"
- save %!build.setting%
- write out "kept"

Show
- write out "build cache: %!build.setting.cache%"

Drop
- remove %!build.setting%
- write out "dropped"
```

`Show` printed `build cache: use`. After `Keep` it printed `build cache: skip`, in a new run. After `Drop` it printed `use` again: the setting went back to its default.

The row is kept in the app's `.data/setting/data.sqlite`. A saved key is kept the same way, in plain text; see [keys](keys.md). Save only the settings you mean to keep: `save %!llm.setting%` saves the whole llm setting, which includes the model key.

The actions: `os/system/modules/setting/save.description.md` and `remove.description.md`.

## The database's settings

`%!db.setting%` holds how a [database](databases.md#settings) is used:

| Setting | Default | What it is |
|---|---|---|
| `%!db.setting.synchronous%` | `normal` | `normal` or `full`: whether each save waits for the disk |
| `%!db.setting.open.max%` | not set | the most databases that are open at once, a whole number of 1 or more |

## From the command line

A flag is a path on the app: `--<path>=<value>` writes it for that run, as `set %!app.<path>% = <value>` would. A module's setting is reached through `module`:

```bash
plang Start --module.llm.setting.cache=skip
```

Other paths on the app need no `module`: `--build.setting.cache=skip`, `--test.setting.parallel=1`, `--channel.setting.format=plang`. Several options at once are a dict at the setting's path: `--debug.setting={"goal":"Start","step":3}`.

`--debug`, `--build` and `--test` switch a mode on, and so does a flag that sets something on one (`--debug.setting.goal=Start`). `plang Show --build.setting.cache=use` runs a build, not the goal `Show`.

## What the command line refuses

The line is refused with `ArgumentRefused`, or an `UnknownSetting` or `ChoiceInvalid` error, and nothing runs:

```
[UnknownSetting] '--nosuch.setting.x' names nothing on the app: 'nosuch' is no member of app. The command line sets what exists.
[ArgumentRefused] '--module.llm.setting.cache=bogus' can't be written: 'bogus' is not a cache option. Valid: use, skip
[ArgumentRefused] '--test=math' can't be written: test is on or off (--test, --test=false) or its members (--test.<member>=…).
[ArgumentRefused] 'Show' is a second goal: the line names one goal, 'Start'. A value is Show=…, a setting --Show=….
[ArgumentRefused] 'module.llm.setting.cache' is no goal: a setting is written --module.llm.setting.cache=…, a value module.llm.setting.cache=….
```

- A value given to a mode word (`--debug=Start`) is refused: to debug one goal, `--debug.setting.goal=Start`.
- A path nothing on the app answers is `UnknownSetting`.
- A value outside a closed set is refused, naming the valid values.
- A second bare argument is a second goal and is refused.
- A setting's path written without `--` is refused as a goal.

To run some tests only, hand the test list where they are: `plang --test --test.list=module/math`.

## Not tried

Precedence between a saved row and a flag for the same setting was not tested: the one run that tried it ran a build instead. A setting of another actor than the user, and the system's row, were not tried.
