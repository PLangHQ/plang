# PLang App Execution Flow

How the app starts and how a goal, its steps and their actions run.

## Starting

`app.Start(goal)` (`app/this.cs`) loads the app's identity, reads the shortcuts, checks that every actor has its channels, and then runs one thing:

- an app whose build is on runs the builder (`build.Start`);
- a testing app runs the test runner, `/system/test.goal`;
- otherwise it loads the named `.goal` (`Start` when none) and starts it on the **User** actor, through the app's `on.start` moments.

The run ends when its tasks do. A failed run is shown once, by the plang goal `/system/error/Show`.

There are two actors, `System` and `User` (`app/actor/list/this.cs`). Each has its context: its variables, its calls, the events it bound and its channels. `%!goal%`, `%!step%`, `%!error%`, `%!event%`, `%!channel%` and `%!test%` are shortcuts, plang goals under `os/system/shortcut/`, that answer what their asker is in.

## Goal, step, action

Running is C# walking the program the `.pr` holds. Each level pushes a call frame, runs what is bound before it, does its work, and runs what is bound after it (`events.md`). A before that fails or cancels is the result: the work doesn't start, and every after still runs.

| Level | Work | Where |
|---|---|---|
| goal | its steps, in order | `app/goal/this.cs` `Start` |
| step list | each step, until one's result says to stop | `app/goal/step/list/this.cs` `Start` |
| step | its chain of actions | `app/goal/step/this.cs` `Start` |
| action chain | each action, until a return, an exit, a failure or a handled stop | `app/goal/step/action/list/this.cs` `Start` |
| action | one attempt of the module's handler, with its clauses | `app/goal/step/action/this.cs` `Start` |

A goal holding a step the build could not fix does not start (`GoalBroken`, `build-checks.md`). The actions are shared by every run, so what a run makes (a property's `Data`, a variable) lives in its context and frames, never on the program.

A successful action's result is `%!data%`, which the next action or step can read until another action succeeds. It is the last data returned to the goal you're in: each goal has its own, and an event doesn't influence it (`goals-steps.md`).

### Clauses

`on.error`, `on.cache` and `on.timeout` are clauses: actions bound on the moments of the action before them, never started as steps of the chain (`architecture.md` "Clauses"). One attempt is the deadline, the cache lookup, the dispatch and the cache store. A failure then goes to the action's own `on error`, and after it to the actor's error events.

### Bodies and loops

A condition's branch is the action's `Child`, a list of steps; steps indented under an `if` are placed there by the build (`build.fold`). A condition on one line has its body there too.

A `foreach` runs, per item, the actions that follow it in its chain, up to the `write to` at the chain's end that keeps the loop's own answer. Which actions those are is the loop's `Body`, a chain of their own, worked out from the chain it stands in the first time it is asked for, at the loop's first run, since a build puts actions into a chain after it is read (`action/loop/this.cs`, `action/list/this.cs` `Body`). The chain it stands in skips them however the loop ended (it went well, failed, was recovered or ignored by `on error`, was answered by a cache, or was cancelled by an event), so they never run a second time. So a clause, an `if`'s branch and a nested loop behave in an item as they do anywhere. Each item's frame binds `%item%` (and `%key%`).

A recovery (`on error`'s own actions) and a condition's body are such chains too. Whoever makes a chain attaches it (`Attach`: the `.pr` readers and the formal reader), so its clauses take effect and a loop in it knows the chain it stands in.

A cancelled run starts no more actions, except one that belongs to the action just ended (its `write to`), which still keeps what that action answered.

## Errors

An error is a value: an action answers a failed `Data` holding an `app.error`. A failure ends the chain, the step list and the goal, and goes to the caller, unless an `on error` or an error event takes it. A .NET exception that reaches an action becomes an error (`Error.FromException`, or the error an `AppException` carries).

`%!error%` is the first unrecovered error on the live call chain (`architecture.md` "Calls").

## Variables

A handler's properties are `Data<T>`, made for the run from what the `.pr` holds. A `%…%` inside one is read when the handler asks for its value (`Value()`), not before. A reference is parsed once (`app.type.item.variable`), with its hops: a member (`.name`), an index (`[0]`), a method, or a `!` name for the binding's own properties.
