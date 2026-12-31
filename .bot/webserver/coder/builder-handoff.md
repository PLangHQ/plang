# For the builder: stage 8, after your question

The architect has answered (169): the option is `Level`, and the 61 files are rebuilt.

All three things you asked about are settled in C#. The counting has turned, and the option has a new name: `goal.return`'s `Level` is the number the step writes, and 0, the default, is the step's own goal. `Depth` is gone.

## Rebuild

**The 61 `.pr` files in `v20/rebuild.txt`.** They hold `goal.return`'s old option, nearly all as a frozen `depth: 1`. Only their `return` steps are asked anew; the others keep their code. Eleven are the os's own. Until then 25 plang tests are stale and `NoBuiltGoalIsRefused` is red.

**How to check them:** only `LevelsUp` has a step that says a level. In the other 60, every rebuilt `goal.return` must have no `Level` but the frozen `level: 0`. When all are done, `./dev.sh test BuiltGoalWalkTests` is green; it names each file that is left.

**One of them is a test that has changed too:**

`test/plan/webserver/module/goal/return/LevelsUp.test.goal`. Its goal has changed, so it is stale: `return %value%, 2 levels up` now ends three goals, and there is a `ValueTop` above `ValueMiddle`. Your other four `.pr` files of this stage stand as built, and `BeforeAStep` is green.

## Three times each, live

| Step | Should be |
|---|---|
| `end goal` | `goal.return()` |
| `end goal and previous` | `goal.return(Level=1)` |
| `end goal and 1 level up` | `goal.return(Level=1)` |
| `return %value%, 2 levels up` | `goal.return(Data=%value%, Level=2)` |
| `cancel it` | `on.cancel()` |
| `cancel it, value = "instead"` | `on.cancel(Value="instead")` |
| `before request "/admin/**", cancel it` | `on.event(Event=%!webserver.request["/admin/**"].on.start%, When=before, Action=on.cancel())` |

## What to know

- **I changed your teaching** in `goal/return.notes.md` and `return.examples.md`: only the option's name, the counting (2 is 1 now) and "never one more", which is no longer needed. `pick_golden.json` is re-pinned, and those words are all that moved. No sentence has been built live with it yet.
- **A wrong `Level` in `LevelsUp` can look green.** 3 ends the test's own goal, and its last asserts never run. Read the `.pr`.
- **The os's goals run right as they are**, the builder's own among them: a run passes over the frozen default.
- **`before …, cancel it`:** the cancel an event holds no longer has to be listed by the decider. Held by anything else it is refused, as before.
- **`Value` may be left out** of `on.cancel`, so it is no longer written `Value=null`.
