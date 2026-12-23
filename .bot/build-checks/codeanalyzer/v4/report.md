# v4 — build-checks af7655517..e3e5a0342 (25, 26, 27)

Verdict: **FAIL, small**. The code is right in everything tried; two of the things asked to be mutated have no red test. Tests (and one line).

## Findings
1. **In parallel, the nested-loop row can't fail** (`ForeachChainTests.AnItem_RunsTheStepsChain`). With the old copy put back for `Started` only: 4 rows red (clause, `if`, `if`/`else`, `on.cancel`), the nested loop green. It does run the trailing action once too often there, and that fails with `VariableNotFound` inside the loop's task, whose result the test never reads. Assert the task's result (`await task.Wait()`, `IsSuccess`) when the loop answers a task.
2. **The end of an item's range is unpinned** (`loop/foreach.cs`, `code.CountRaw - keeps.Count`). With `code.CountRaw` (each item runs the keeps too) `ForeachChainTests`, `ForeachTests`, `RefusedAnswerBuildTests` stay green. A row that tells them apart, run both ways: `loop.foreach(Collection=[1, 0], Item=%i%); math.divide(A=1, B=%i%); variable.set(Name=%r%, Value=%!data%)` — `%r%` is unset; with the mutation it is 1.
3. **`Ends`: `&& !result.Handled` is unpinned**, and by reading unreachable: an attempt clears `Handled`, `on.cancel` answers a success, `on.error` marks the call. Drop it, or name who answers a handled failure.

## Older than the branch (not a fail)
4. A `foreach` in a `Recovery` (by reading, also in a held action) runs no items: `Step?.Code.After` doesn't find it. `goal.call(Missing); on.error(Recovery=[loop.foreach(Collection=[1, 2]), list.add(Value="ran")])` logs `ran` once and succeeds.

## The parallel half, and what differs from the old copy
- Red on the old copy in parallel alone: clause, `if`. Nested loop: finding 1.
- Stop ends the item, not the loop: red when a stop ends the loop. No cancel catch: red.
- `Start` against `action.Start` in a list: it breaks on `ShouldExit`/`Handled`, runs a condition's branch, turns exceptions into errors, checks cancellation between actions. A loop that works today and changes: one with `on.cancel` in its item now leaves the rest of that item, as a step does.
- `on.timeout` in an item: `Timeout` ends the loop; with `on.error(Ignore)` both items run.

## Per item (1,000 items, one `variable.set`; A = 2c6ea49c4, B = e3e5a0342, A B A B)
| | A | B |
|---|---|---|
| bytes, one after another | 16,298 | 16,570 (+272) |
| bytes, parallel cpu 1 / 4 | 41,253 / 41,245 | 41,515 / 41,505 (+262) |
| µs median, Release (load 10) | 16.7–22.7 | 16.6–26.0 |
Debug times, one round each, read higher for B one after another (58–71 against 93 µs); Release ranges overlap, so no time finding. Bytes with tiered PGO off. `run.sh` has no part with a loop. The measuring test was temporary.

Mutations announced and reverted; tree clean.

## Recheck at 22cc4770a (280b64979): PASS
1. Old copy in `Started` alone: 5 rows red, the nested loop among them.
2. Range to `code.CountRaw`: only `ALoopThatFails_KeepsNoItemsAnswer` red.
3. `!result.Handled` dropped.
ForeachChain 10, Foreach 9, RefusedAnswerBuild 28, Match 67 green.
