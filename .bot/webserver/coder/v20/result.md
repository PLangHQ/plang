# v20: stage 8, after the builder's question

Code and tests: `b0ed903128`, and `3ae1d9a747` for `Level`. No member is added to the locked core.

## The four

1. **Levels up (165).** `goal.return` takes what the step writes, 0 by default, in an option called `Level`, not `Depth`. Why is below. `ReturnDepth` still counts every goal that ends, so `return` adds the one the step is in, and nothing else in the runtime moves. Below 0 is 0, as before.
2. **`before request "/admin/**", cancel it` (166)** passes the build's check. Only a cancel that `on.event` holds does: many actions hold another (`route.add`, `http.request`), and there it is refused still.
3. **What a `cancel it` gives is stored as it is (167).** Below.
4. **`on.cancel`'s `Value`** may be left out. One line of the surface golden: `Value : item required` → `Value : item`.

## `Level`, not `Depth`: where I left the ruling's words

The ruling says `Depth`. I first did it so (`b0ed903128`), and the gate gave 264 new reds. A `.pr` freezes the default of every option a step leaves out, so that a later runtime runs it as built. Every plain `return` therefore says `depth: 1`: 61 `.pr` files here, the os's own among them, and every app out there. With the new counting each would have ended the goal that called it too, with nothing said.

With a new name plang already does the right thing:

| Built before | At run | When built again |
|---|---|---|
| `return` (frozen `depth: 1`) | passed over: ends its own goal, as built | the step is asked anew |
| `return %x%, 2 levels` (`Depth=2` written) | refused: "goal.return has no property Depth; rebuild the goal" | the step is asked anew |

`TaskTests.AReturnBuiltWithDepth_EndsItsOwnGoal_OrIsRefused` holds both. Another name than `Level` is as good; it can't be `Depth`.

**What it costs:** plang's own rule is that a `.pr` with an option that is gone is out of date, so all 61 must be built again (`v20/rebuild.txt`): 11 of the os's, 25 plang tests and `LevelsUp`, and 24 goals they call. They run right until then; only the tests stand as stale, and `NoBuiltGoalIsRefused` is red. That is more than the ruling says, so it is a question (`v20/verdict.json`).

## How the set knows

```plang
- before action file.read, call CheckAge
- read 'real.txt', write to %content%
```

The build writes the set with `Type=file`, since that is what a read answers. The `.pr` can't say whether a type came from the build or the step, so the run has to say that the read never answered:

- When an event answers in an action's place, that answer is laid on the frame the action stands in (`goal/step/action/this.cs`), through the `SetItem` a frame has already.
- The set asks for it (`variable/set.cs`), and keeps the value unconverted only if it holds the step's answer (`%!data%`) and it is that very value.

I didn't use `Handled` for it. A copy of a value carries it, so `return %content%` later on would have been read as a cancel.

A cached answer goes the same way as an event's inside an attempt, so the two are told apart: one is converted as the action's own answer is. There is a test.

## What I settled

- **A type the step itself says is passed by too.** `read x as text, write to %y%` with a `cancel it, value = 5` gives the number 5, since the `.pr` can't tell the two types apart. That is 167's "stored as it is", read strictly.
- **An error event's `cancel it`** counts the same as a before event's.

## Tests

- New: `CancelTests.WhatACancelGives_IsStoredAsItIs` (4 cases), `ASetThatKeepsNoCancelledAnswer_MakesItsType`, `MatchTests.ACancelAnEventHolds_Stands` (2). Red before the code, but for the two that hold what must not change: `ASetThatKeepsNoCancelledAnswer_…` and the case where something other than an event holds the cancel.
- Changed to the new counting: `GoalReturnTests` (`Return_DepthGreaterThanOne_…` is now `Return_Level_EndsThatManyGoalsAboveItsOwn`), three in `CancelTests`, one in `ErrorTests`, one in `FormalReaderTests`, and `TaskTests.AReturnOfTwoLevels_…`, now `AReturnOneLevelUp_…`.
- `LevelsUp.test.goal` has one more goal, `ValueTop`. `test/plan/event-action/start.goal` and `start.md` say `1 level up`.
- Re-pinned and read: `pick_golden.json` (the changed words only) and the surface golden. `ConfirmTemplate`, `ConfirmActionTemplate`, `LineTwin`, `PickOption` and `TypePage` didn't move.
- `BeforeAStep`, `EndsTheGuard` and `AGuardsStatus` pass on the builder's `.pr` files.

## Smells

Checked against the diff: second answer, fork, late stamp, creative name, verb+noun, flat copy. One to look at: `on.event` and `on.cancel` are asked for by name in `pick/list/this.cs`, as `event/call/this.cs` does. The action can't answer it without a new member on the locked core. New name: `isCancelled`, local to the attempt.

## The gate

`./dev.sh full` on `3ae1d9a747`, the last code commit.

| Suite | Total | Red |
|---|---|---|
| Modules | 9,796 | 46 |
| Types | 1,486 | 0 |
| Wire | 726 | 0 |
| Data | 1,024 | 0 |
| Generator | 207 | 0 |
| Runtime | 1,675 | 0 |
| `plang --test` | 708 | 0 fail, 671 pass, 36 stale, 1 skipped |

The reds in Modules:

- `BuiltGoalWalkTests.NoBuiltGoalIsRefused`, **new and mine**: the `.pr` files with the old option (above). Green when they are rebuilt.
- `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red in the baseline too.
- 44 of stage 5's stubs: 21 in `ErrorPageTests`, 23 in `LayoutTests`.

The 36 stale: 25 built tests with the old option, `LevelsUp`, and ten of stage 5's.

**Checked after the answer (169),** in the gate's logs, since no code has changed since: `NoBuiltGoalIsRefused` names 131 refusals, all of them `goal.return`'s old option, in exactly the 61 files of `rebuild.txt`. 26 of the 36 stale tests are in that list; the other ten are stage 5's, never built. So the rebuild closes every red and stale test this stage made.
