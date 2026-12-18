# Builder handoff — identity, stage 3

## New module: `app`
`PLang/app/module/start.cs`, class `start` directly in `app.module`. The registry names such an action module `app`.
Teaching: `os/system/modules/app/`.

### `app.start`
Starts the app in a folder: it is made as a sub app of the app running the step, given its settings, variables and
modes, and its goal is run.

| parameter | type | meaning |
|---|---|---|
| Path | path, required | the app's folder |
| Goal | text | the goal to run (Start when none) |
| Setting | dict | setting paths → values (`channel.setting.format`) |
| Variable | dict | the app's user's variables (`name="x"`) |
| Mode | dict | `debug` / `test` / `build`, each true or false |

Natural language that should map to it:
- `run app '/myapp'` → `app.start(Path="/myapp")`
- `run app '/myapp', goal=Process, name="x"` → `app.start(Path="/myapp", Goal="Process", Variable={name: "x"})`
- `start app %folder% in debug mode` → `app.start(Path=%folder%, Mode={debug: true})`

What to validate:
- `run app …` picks `app.start`, not `goal.call` or `terminal.*`;
- a named value after the goal is a row of `Variable`, never a `Setting`;
- `Mode` only for the three words.

The command line is this action: `plang Start name=x` reads into it.
