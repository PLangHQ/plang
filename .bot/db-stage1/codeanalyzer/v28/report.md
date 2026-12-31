# v28: run 7's end, tests for tester v27 (HEAD `eb74a2ebf`, against v27's `952d81059`)

**Verdict: PASS**
**Next bot: tester**

## What changed
Two test files. No production file differs from `952d81059`, which passed, so v27's passes over it stand, and no bench is due.

## The tests hold their lines
Each line of `PLang/app/module/db/source/list/this.cs` was broken (announced, reverted, `git status` clean):

| Broken | `DataSourceStackTests` (41) | `DataSourceSetupTests` (47) |
|---|---|---|
| nothing (three runs) | 0 red | 0 red |
| `parent.Actor != context.Actor` out of `Of` (line 249) | 1: `AGoalCalledInParallelOnAnotherActor_IsOnData` | not run |
| `Running` answers `source` as it got it (line 318) | not run | 4: `ASetupGoalsStep_MayNameItsOwnDatabase` (both), `AGoalItCallsOnAnotherActor_MayNameItToo`, `AnEventsWriteWhileItIsSetUp_IsPartOfIt(True)` |
| `Running` doesn't walk to `at.Parent` (line 319) | not run | 1: `AGoalItCallsOnAnotherActor_MayNameItToo` |

Both of tester v27's findings are closed. The parallel test waits for its task, not on a sleep.

## The tests read
Names and comments say what holds. No finding.

## Not run
The full suite (the coder's gate on `aaa1df022`; only `.bot/` changed after it). The bench: no production change.

## Open, not blocking (unchanged from v27)
- A backup copied over a database with `cp` isn't seen (`v24/report.md`): the architect's, whether the docs say so.
- The moved-link tests have no `RunOn(OS.Linux)`, and `Look` looks on Linux only.

### Verdict: CLEAN
The two missing tests are there and each goes red without its line.
