# v9: stage 3, the root app and `app.start`

Trace: `trace.md`. Architect's answers:
- Q1: `app.start` takes the parsed line.
- Q3: depth is fine.
- Q4: the Executor runs the root's `app.start` action and never its Start.
- Q5: the refusal stays.
- Q6: build it and watch.
- Q7: each app has its own identity.
- Q2 (the name `start`): with Ingi. The behaviour commits wait for it.

## Commits, in order
1. **Done: mechanical** (db600fc14). Tests go through `Parent.App(folder)` and `Root.App(folder)`.
2. **50 + 53 + 54: one birth method** (independent of Q2).
   - `app.@this(path.file.@this folder, origin.@this origin)` is the only constructor. The public `(string, environment, wiring)` and `(string, actor)` go. `environment` is a setting like any other.
   - `origin.Filesystem(file folder)`. The code origin is `code(wiring, store)` and hands its store. The actor origin hands `<folder>/.data`.
   - `filesystem(file folder, file store)`:
     - root = `folder.Location(this) ?? folder`, and the same for store;
     - os = a path made from `AppContext.BaseDirectory`, joined with `os` (`Combine`), and asked its `Location`;
     - `Land(string)` goes (54).
   - `file.Combine` returns `file` (a covariant return, 53), and `file.Location` returns `file` (internal).
   - The app's store and the settings' store are reached through `filesystem.store`, not `/.data` resolved in the root.
   - Callers:
     - Executor makes its folder a path once.
     - Resume and test/list pass `filesystem.root` whole.
     - Tests use `Parent.App(folder)`, `Root.App(folder, wiring)`, and `maker.Sub(folder)` for the 83 sub apps of a test app's actor.
3. **51: channels over the parent's** (independent of Q2).
   - A channel list is born over a parent list. A name it doesn't hold is the parent's; what it registers is its own.
   - The origin answers the parent list: an actor answers its own list, the code answers none. The actor origin's `Console` becomes false.
4. **After Q2: 52 + 14.**
   - The `app.start` action (`module/start.cs`, plus the registry rule for an action directly in `app.module`). It takes the folder, the goal, the line's settings, its variables and its mode words, and does Configure's f-l on the app it makes.
   - The Executor makes the root at `/`, with its stores in app data (21), and runs the root's `app.start`.
   - Teaching in `os/system/modules/app/`.

Each commit gets a sweep and a `plang --test` run.
