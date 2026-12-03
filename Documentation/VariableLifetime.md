# How long a variable lives

## Variables

- **A run** is one start of a goal from outside: `plang` at the console, one web request, one iroh call, one scheduled
  job, one goal started with `dont wait`. Its variables start empty (apart from `%Now%` and the like) and are gone when
  it ends. Nothing is kept between runs except what is stored: a file, the database, a setting, the cache.
- **A goal called and waited for** (`call goal X`) uses the caller's variables: what it sets is there when it returns.
- **A goal called with `dont wait`** gets a copy of the caller's variables. What it sets is not seen by the caller.
  A running program, a stream or a connection is not copied: both goals have the same one.
- **`return %x%`** ends the goal and gives `%x%` to the goal that called it. `call goal X, write to %r%` puts it in
  `%r%`; without `write to`, it keeps its name. `return %a%, %b%` gives both, `return %user.name% as %name%` renames.

## Values that must be closed

Some values hold something open: a program started with `start terminal`, a file read as a stream. They are closed
(disposed) by plang:

- **The goal that first writes the value to a variable owns it.** A program started with no `write to` is owned by the
  goal of that step.
- **When that goal ends, the value is closed**, unless the goal returns it with `return %x%`. Then the goal that called
  it owns it, and it is closed when that goal ends, unless it returns it too, and so on up.
- The goal ends however it ends: after its last step, `end goal`, or an error.
- **Writing something else to the variable does not close it early.** It is closed when its goal ends.
- **Handing it on gives the same value, and does not change who owns it.** Passed to another goal as a parameter
  (`call goal Send b=%bot%`, `start listening, on incoming call Allow bot=%bot%`, `on output line call OnLine b=%bot%`),
  to a goal called with `dont wait`, or to a goal for each line of a program (`%process%`): the other goal gets the
  program itself and can `write out ... to %b%`. It is closed when the goal that owns it ends, and the other goal finds
  it closed after that.
- **A parameter is read when its step runs.** `start listening, on incoming call Allow bot=%bot%` gives every call the
  program that `%bot%` held when the listening started. A new program written to `%bot%` later, in another run, is not
  seen by the listener. To reach the newest one from every run, write it to an app variable (`%!app.bot%`, below).
- What the incoming goal (Allow) sets is seen by the goal it lets in: they share the run.
- **It cannot be cached.** A cache that runs in another process (redis) cannot hold a running program, so such a value
  lives in the goals that own it.
- **Returned out of the run** (the first goal of a web request or an iroh call returns it): when a goal of another run
  called it and writes it to a variable, that goal owns it. Otherwise plang does not close it; a program then runs until
  it ends, `stop process`, `drain app`, or the end of the app.

```plang
Start
- call goal StartWorker
/ %worker% runs: StartWorker returned it, so Start owns it
- write out "job" to %worker%
/ Start ends: %worker% is stopped

StartWorker
- start terminal /usr/bin/worker, write to %worker%
- start terminal /usr/bin/helper, write to %helper%
- return %worker%
/ StartWorker ends: %helper% is stopped, %worker% goes to Start
```

## App variables: `%!app.name%`

A variable written as `%!app.name%` lives as long as the app. Every goal in every run reads and writes the same one:
`plang` at the console, a web request, an iroh call, a goal started with `dont wait`.

- **The app owns its value**, not the goal that wrote it: it is not closed when that goal ends, and it needs no
  `return`.
- **Writing a new value closes the old one.** The last write wins.
- It works like any other variable: `%!app.bot.Id%` reads a member, `set %!app.user.name% = "x"` writes one.
- It is in memory only: it is gone when the app ends, like any other variable. Store what must outlive the app.

```plang
StartClaude
- start terminal "claude", parameters [...], on exit call OnExit, write to %!app.bot%

OnExit
/ claude ended: start a new one; writing it to %!app.bot% closes the old one
- call goal StartClaude

Message
/ an iroh call: reaches the claude that runs now
- write out %userLine% to %!app.bot%
```

A program that plang closes (a new value replaced it, or the goal that owns it ended) does not call its `on exit` goal.
`on exit` runs when the program ends by itself or by `stop process`, so an OnExit that starts a new one cannot loop.

## For runtime (C#) developers

- `MemoryStack` writes call `CallStack.Own(value)` for every value that is `IDisposable` or `IAsyncDisposable`. The first
  owner is kept: `Own` does nothing for a value that already has one (in any run). A module that makes such a value
  without writing it to a variable calls `context.CallStack.Own(value)` itself (TerminalModule's Start does).
- `Engine.RunGoal` hands the values of the goal's `Return` to `CallStack.ExitGoal(returned)`. ExitGoal disposes what the
  frame owns, except a returned value, which moves to the calling frame.
- `CallStack.OwnByApp(value)` keeps a value alive until the app ends: used by the app's memory stack and by steps built
  with `start process` before 0.1.19.164.
- `%!app.name%` is `name` in `Engine.AppMemoryStack`, a memory stack (`MemoryStack.NewApp`) that every engine, a
  rented one too, takes from the root engine. `MemoryStack.GetObjectValue` reads `!app` there and `MemoryStack.Put`
  writes `!app.name` there; it is never in a goal's variables, so the `dont wait` copy does not copy it. In the app's
  memory stack a write owns by app and closes the value it replaces.
- `PlangProcess.Dispose` (plang closes it) stops the program without calling its onExit goal; `Stop` (`stop process`)
  calls it.
- `CallStackFrame.Disposables` is a separate list, for the module instances a goal used (`BaseProgram`); they are
  disposed when the goal ends and are never returned.
- `context.AddVariable(value, dispose)` keeps a hidden variable on the goal's frame. Its dispose function runs only when
  it is removed (`RemoveVariable`), not when the goal ends.
