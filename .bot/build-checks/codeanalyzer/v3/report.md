# v3 — build-checks 09cd34c1f..de314bf4c (the write-back as Route, decisions 19, 21–24)

Verdict: **FAIL, small**: one guard of the write-back has no test, and one byte bound leaves no room. The code itself held everything tried. Tests only.

## Findings
1. **The "whole variable" guard is unpinned** (`goal/step/action/list/this.Route.cs:38`, `!string.Equals(variable.Text, input…)`). Removed: `RefusedAnswerBuildTests` and `MatchTests` stay green. Without it a probe writes back over `%people%` for `List="all %people%"`, `[%people%]`, `[1, %people%]` and `"%people%%people%"`: the program's list is replaced by the query of something else. `AQueryOfNoVariableOfItsOwn_IsLeftAlone` has `[%a%, %b%]`, which the count guard alone catches. A row `[1, %people%]` (or `"all %people%"`) pins it. With the guard, `Count != 1` on line 35 is redundant except as the index's guard.
2. **`CacheWrapTests.ItsKey_TakesOneDigestOfWhatAVariableHolds`: the bound does not sit between its two states.** Measured five times: one = 3,917,224, key = 7,829,160–7,829,360, ratio 1.9987 against a bound of 2 — about 5 KB of room in 7.8 MB (the coder's red was 1.5 KB over). The other state is, by the test's comment, over 5 (not rebuilt here). `< 3 * one.Bytes` guards the same claim. Older than this range.

## Held
- **Decision 19:** every read assigns every step's `Error`; only open steps raise questions. No `StepUnconfirmed`: 2 red. An old `Error` never cleared: 4 red.
- **One place:** the write-back is where the step takes its code; no second loop, no `warned`. A kept step is never judged again, so never written twice.
- **24 (probes):** a clause between a query and its set → taken; a clause then `output.write` → written back, set before the clause; two sets after one query → neither writes back; `output.write` between → written back. In a recovery: nested `if`, `if`/`else`, `if` with a later action → right.
- **23 / `Belongs`:** askers are `Attach`, `Chain` (`Anchor`), the formal reader and `Build`'s held check; the last two ask with null, unchanged. `before` is the step action, so a clause between the condition and the set doesn't get round it (`BodyBesideCondition`, probed). A clause after a refused set would attach to the set, not the condition: only reachable in a step that is refused, or in a `.pr` built before this (not looked for: `.pr` files are closed to my shell). `condition.compare` keeps its set (probed).
- **Mutations, all red:** body handed nothing; clauses not skipped; any later reader takes; recovery handed nothing; no `IsLookup`; no `IsProgram`; old `Belongs`.
- **Teaching edit** (`list/query.notes.md`): PickList 8, ConfirmTemplate 2, LineTwin 1, PickOption 19, TypePage 10 green; ModulePage only the known red.
- NullBirth 25, BrokenStep 11, CacheWrap 90 green.

## Bench
Not run: what moved since v2 is the build's read, and `keep.Belongs` at a program's read, which adds one name comparison and allocates nothing. None of the bench's parts measure either.

## Recheck at af7655517 (67cf47ccf, tests only): PASS
1. `[1, %people%]` row: with the guard removed it is the one red of 67 (MatchTests).
2. The bound is 2.5 (good 2.00; the coder measured a digest of each row at 3.09, which I did not rebuild). CacheWrapTests 90 green.
