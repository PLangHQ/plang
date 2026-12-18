# v10 — decision 107: the command line sets the app by its own paths (generic)

Ingi: one generic rule, no per-mode code. The order to build in:

1. **Empty on the way is made.** `item.Child` (the write-in door) makes a member that holds nothing from its
   member's type, empty, and writes it, so `%!app.debug.setting.goal% = Start` makes `app.debug`.
2. **Bare `--a` makes `app.a`.** The same walk with nothing written at the end.
3. **debug and build become plang values** with an empty birth and `ISetting`, [LlmBuilder] and a public setter on
   `app.debug` / `app.build`. The app starts what it holds at `app.Start`: debug's Activate (and its call timing),
   build's cache skip.
4. **test: on means present.** Reshape test so that `--test` makes a member whose presence opens the session at
   `app.Start`; `--test.setting.x` sets its options and makes it too.
5. **A shared object is never written.** An added property on a module, goal or step the app shares is refused.
6. **`line` value** at `app.module.line`: reads the words (goal, `--path[=v]`, `name=v`, `build` alias, json values,
   refusals). `start(folder, line)` writes each path on the requested app, sets the variables, and hands the goal to
   `app.Start`. Mode, IMode, `actor.setting.Mode`, the per-mode branches and `goalFile` go.

Tests first, each red without its piece. Golden re-pinned under 107.
