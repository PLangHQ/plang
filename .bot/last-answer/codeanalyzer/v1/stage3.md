# Stage 3, checks 1, 2 and 4 (9b0f9a6ec, 5594990de)

Verdict: **NEEDS WORK** (coder). The patterns are the right ones: each check reads the answer's code, never the step's words, and the mark is asked of the catalog's action beside `[Question]`.

## 1. Check 1 misses an indented body
`goal/step/this.Validate.cs:84` calls `Code.Unanswered()` with `block: false`. `Unanswered` treats a chain as a block only when it sits inside an action (`Child`, a recovery, after a loop). A body written as indented steps is steps of its own, so its first one is never a block's first.

Probe, through the real build with the writer mocked:

| source | answer | result |
|---|---|---|
| `if %x% is true, write out "a"` | `condition.if(Left=%x%) { output.write(Data=%!data%) }` | refused |
| `if %x% is true` / `    write out "a"` | `[0] condition.if(Left=%x%)` `[1] output.write(Data=%!data%)` | **builds** |

The plan says `%!data%` first in a block is refused. The step's own place says it (it is indented deeper than the step before it), so the step can pass `block` itself. `DataBuildTests` has no indented row.

## 2. Check 4 breaks a step on a retry, and the writer is never told in time
`goal/step/list/this.cs`, `Unused` and `Kept`. While the next step has no code, a calculation counts as used and its step is accepted. Once the retry answers that next step, `Kept` refuses the accepted one. There is no third round.

Probe: `add 1 and 2` / `write out "b"`. Round 1 answers only step 0 (`math.add`, accepted). The retry asks for step 1 alone (`has no entry`). Round 2 answers it, and step 0 is now refused: the goal is saved broken with a reason the writer never saw.

The calculation is unused whatever step 1 turns out to be only if step 1 has no `%!data%` to say and no goal to call, which isn't known in round 1. So the fix is to let that refusal be answered (step 0 joins the steps asked again), or to refuse in round 1 when the next step's words and picks can't use it. The first is the smaller.

## Smaller
- Pattern 12: `this.Route.cs`, `Recovers` makes a handler and builds a throwaway event to learn whether a clause is an `on.error`. The clause's action is the one to answer.
- `this.Route.cs:48`: the local `ReadsData` is now only `Data(action).Any()`, which `Uses(Action)` also says. Drop it.
- The four assert `Build()` methods are the same line with a name in it. Fine as it stands.

## Locked core
Added non-private members, with the decision: `action.IsCalculation` and `app.Attributes.CalculationAttribute` (decision 7, Ingi's yes for the mark; surface re-pinned). `app.module.assert.Unvarying` and the asserts' `Build()` are in a module, not the core. `Unanswered`, `Unused`, `Uses` are internal. `Route` is unchanged in surface.

## Re-read: 328304335 and 8e99b5aa8
Both findings are fixed. `%!data%` first in an indented block is refused (probe, the retry says so), and a calculation before an unread step is asked again with it. `Recovers` and `ReadsData` are gone. Stage 1's 5 and 6 are done, apart from the stale `%message%` in `io-channels.md:242`.

- **Row 48 is red in the test, not in the code.** `DataBuildTests.DataFirstInAnIndentedBlock_TheStepNotNamingIt_IsRefused` (line 87) reads `Steps()![1]`, but the saved `.pr` folds the indented step into the `if`'s body, so there is one step. Its earlier assertion (refused) passes. The other three red tests there are the `Key` rows that wait for Ingi.
- **A reason that may not be true.** A calculation refused because the next step is still open is told "is used by nothing ... keeps it with a variable.set". A writer that follows it can add a variable the step never asked for, and that answer is taken. For the builder to measure with check 4.
- Older, seen while probing: when the only indented step under an `if` stays refused, the goal ends `GoalInvalid` ("the if runs nothing") and no `.pr` is saved, where a refused one-line step is saved broken.

Stage 1's finding 1 waits for Ingi (`before.Start`'s signature), and 8 is open. The branch stays **FAIL** on those two.

## Not checked
The known red rows (ScopeTests 4th row; the three `Key` rows) and check 3. Whether the 25 marked actions are the right 25: I read the list, not each action.
