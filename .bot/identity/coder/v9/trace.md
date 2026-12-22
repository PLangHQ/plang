# Stage 3: trace (before the go)

## 1. What Configure does (Executor.cs:31-162), and where each part lands through `app.start`

| # | Today | Line | After (14, 52) |
|---|---|---|---|
| a | `plang build` → `--build` | :35-36 | the Executor's job: it reads the line |
| b | makes the one app: `new app(startupDirectory, wiring: none)` | :42 | the Executor makes the **root** at `/`, keeping its stores in app data (50, 21) |
| c | `WireDefaultConsoleChannels` on System and User: real stdin | :43-44 | the root's actors, which own the terminal; the requested app's actors take these through 51 |
| d | `start.@this.Parse(args)`; a bad line is refused | :55-56 | the Executor's job |
| e | the mode words (debug/test/build) are checked | :63-100 | the Executor's job (they read the line), or `app.start`'s: see Q1 |
| f | the flags are written as settings on `app.actor.list.System.Setting` | :89 | **the requested app's** System settings. The root's settings are not the run's |
| g | debug implies `call.setting.timing` | :104-106 | the requested app's settings |
| h | test mode: `app.test.list.Open()` | :112 | the requested app |
| i | the line's non-flag values become the User's variables | :115-116 | the requested app's User |
| j | debug: `app.Debug = new Debug(System.Context)`, `Activate` | :119-123 | the requested app (`app.Debug` is per app) |
| k | test: `path` = the positional, else `app.filesystem.root` | :128-130 | the requested app's root |
| l | build: `app.Build = new build(...)`, `path`, cache skip → llm cache | :133-146 | the requested app |
| m | `goalFile` on System's variables (`/system/test.goal` in test mode, else `/<goal>.goal`) | :150-159 | `app.start`'s `goal` parameter (52: `- run app '/myapp', goal=Start`) |
| n | `Start()`: `Launch` (Load `/.build/app.pr`, `shortcut.list.Read`, channel `Verify`, build/goal, `on.start`), `Settle`, `Show` | this.cs:492-575 | the requested app's run. The root's own run is the one `app.start` call, and the root never Loads `/.build/app.pr` at `/` |
| - | the run's cancellation cancels every actor | Executor :20 | the root's actors. The requested app's are linked (`actor.Shutdown` → `CreateLinkedTokenSource`) |

Executor.cs:46's identity copy (decision 90) is already gone: nothing sets `user.Identity` at :46, and `test/list/this.cs:187` is gone too.

## 2. Every app birth today, and what 50 replaces it with

- `public @this(string absolutePath, string? environment = null, Wiring wiring = console)` (this.cs:319) → `origin.code(wiring)`.
  - Callers: Executor.cs:42, `Root.App`, Parent.cs:16.
- `internal @this(string absolutePath, actor)` (this.cs:326): the actor as origin.
  - Callers: snapshot/this.Resume.cs:20 and test/list/this.cs:185, both `filesystem.root.Absolute` (53 bans this); `Parent.App`; 83 test sub apps of a test app's actor.
- `private @this(string, origin, environment)` (this.cs:328): the body.
  - `origin.Filesystem(absolutePath)` :338. The code's is `new filesystem(string)` (origin/code.cs:31). The actor's is `new filesystem(string)` plus the IsUnder checks (actor/this.cs:170-182).
  - `environment` is written as a System setting :378-383.
- 50 replaces these with `internal @this(path.file folder, origin)` (53: a path).
  - The origin hands the folder to the disk, `filesystem(folder, store)`. The code gets its store from `origin.code(wiring, store)`. The actor's is `<folder>/.data`.
  - `environment` goes: it becomes a setting written like any other (Root.App's `environment` parameter becomes a `setting.Set` in the helper).
- filesystem today (filesystem/this.cs:18-23) is `(string folder)`:
  - root = `Land(folder)`;
  - os = `Land(Combine(BaseDirectory, "os"))`;
  - store = `Land(folder/.data)`.
  - 54 makes each `x.Location(this) ?? x` on paths, with os a path made from BaseDirectory, `.Combine("os")`.

## 3. Channels (51): where a sub app's actors get them now

- actor/list/this.cs:14-15: System and User are born with `app.origin.Console`. actor/this.cs:153: `new channel.list(app, this, console)`.
- `console` true → at the list's first use (channel/list/this.cs:27-41), `Wire(interactiveInput: false)`: output and error are the process streams, input is a Memory EOF.
- The actor origin's `Console => true` (actor/this.cs:186). So a sub app's actors get their **own** console output and error, and an EOF input. They never see the maker's channels, and a channel the maker registers is invisible to them.
- The code origin's is `Wiring == console` (origin/code.cs:36). The CLI passes none and then wires interactive (Executor :43-44).
- 51: a channel list is born over a parent list, and a name it lacks is the parent's; the origin answers the parent list. The actor origin answers its actor's list and `Console => false`; the code's answers none.

## 4. Collisions and open points

1. **Which app Configure writes to.** f-m are all the requested app's. It exists only inside `app.start`, after the root is made. So either `app.start` takes the parsed line (`start.@this`: its settings, variables, mode words) and does f-l itself on the app it makes, or the Executor gets the app back from `app.start` before it runs. The first keeps one door. The second splits the birth from the run.
2. **Two `start`s.** `app.start.@this` already exists: the parsed command line (PLang/app/start/this.cs; Executor :55, terminal/program:178). 52 names the action `app.module.start`. Inside `namespace app.module…`, `start` would then bind to the action, not to the line: the same hiding that 52 avoids for `app`. Only one module file names `global::app.start` today (terminal/program/this.cs:178, fully qualified), so it compiles. But it's two concepts with one word; maybe the line folds into the action's parameters (see 1).
3. **Depth.** Every CLI run is depth 1 now. The test runner's apps go to 2, and a resume chain loses one of MaxDepth = 16 (this.cs:76).
4. **Root at `/`.**
   - `Launch` Loads `/.build/app.pr` and reads `shortcut.list` from the app's root. The root at `/` must not, so `Start()` splits into the root's (only `app.start`) and the requested app's (the rest).
   - The root's `os` folder and goals at `/` are a filesystem root. Its AuthGate's in-root is the whole disk. That's harmless only if no user goal ever runs as the root.
5. **The actor origin's IsUnder check** refuses a sub app outside its maker's folder or inside its maker's stores. Root at `/` holds every folder, and its stores are in app data, so a project under `~/.local/share/plang` would be refused. Edge case, but real for 21's default folder.
6. **The terminal.** With `Console => false` and 51, the requested app reads the root's interactive stdin. Test sub apps (`Parent.App`) would read Parent's channels: Parent is `Wiring.console` → EOF input, so the same as today. But Parent's output would be shared through one list. Today it's one per actor, so there may be a write-order or concurrency difference under parallel tests.
7. **Identity (21, 90).**
   - Today the requested app's System identity is loaded from its own `.data` store (the app's own key). 21 gives the **root** its key from settings.
   - Question: does the requested app keep its own System identity (`%MyIdentity%` = the app's), or is it the root's? 50 and 21 read as the root having one and the app having its own.
   - No identity is set on the User at a local start today, so 90 is already true.
8. **Stage 7.** The requested app is now always a layer over the root: an empty layer per run (76: no cost while it adds nothing). A plugin it loads lands in its layer, not the root's. That's right for 14, and the byte pin covers it.
9. **Stage 8 / 104:** nothing collides that I can see. The Settle (104) moves with `Start()` to the requested app's run.
10. **Mechanical commit** (db600fc14): the 83 test sub apps of a test app's actor still say `new app(folder, actor)`. They move with 50's door (internal; the folder becomes a path).
