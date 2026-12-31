# For the builder: stage 8

No new action. `cancel it`, `return` and `end goal` are the actions there were (`on.cancel`, `goal.return`); what is new is how far they go. No teaching is changed.

## Build these five tests

- `test/plan/webserver/module/goal/return/LevelsUp.test.goal`
- `test/plan/webserver/module/on/cancel/BeforeAStep.test.goal`
- `test/plan/webserver/module/on/cancel/EndsTheGuard.test.goal`
- `test/plan/webserver/module/route/static/WebFiles.test.goal`
- `test/plan/webserver/module/webserver/request/AGuardsStatus.test.goal`

They are stale until then, and none has been run. The C# tests cover the same behaviour. The other new ones in `test/plan/webserver` (error pages, layout, `before page load`) are stage 5's: leave them.

## Three times each, live

| Step | Should be |
|---|---|
| `end goal` | `goal.return()` |
| `end goal and previous` | `goal.return(Depth=2)` |
| `end goal and 1 level up` | `goal.return(Depth=2)` |
| `return %value%, 2 levels up` | `goal.return(Data=%value%, Depth=2)`, see below |
| `cancel it` | `on.cancel()` |
| `cancel it, value = "instead"` | `on.cancel(Value="instead")` |
| `before request "/admin/**", cancel it` | `on.event(Event=%!webserver.request["/admin/**"].on.start%, When=before, Action=on.cancel())` |

## What to know

- **`Depth` counts the step's own goal:** 1 leaves it, 2 leaves it and the goal that called it. So `end goal and previous` is 2.
- **`return %value%, 2 levels up`** leaves two goals in `LevelsUp`: `ValueBottom` and `ValueMiddle`. A `Depth=3` ends the test's own goal too: its last asserts never run, though it looks green. Read the `.pr`.
- **The teaching has no example of a depth.** `return.notes.md` says only "how many goal levels to leave; left out unless the step says how far (1 leaves the current goal)". If a sentence above doesn't build three times of three, that is where an example is missing.
- **`cancel it` with no goal** is the only action besides a goal call that an event may hold. Any other is refused when the event comes.
- **`cancel it` with no event running** is an error now: 400, `NothingToCancel`.
