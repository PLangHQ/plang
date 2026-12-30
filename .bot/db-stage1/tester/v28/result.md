# tester v28: db-stage1 run 7's end, judged at d8f7d06be: FAIL (one test fails now and then; its cause is in the code)

planghost. Production is as v27 judged it from 24be478b6's side up to aaa1df022 (only tests and `.bot/` since 50605c741), so
the coder's gate stands and the full suite was not rerun.

## 1. major: `ManyWhoComeFirst_SetItUpOnce(2)` is red 16 to 30 times in 100

`[ValueExists] A row with that value is there already`. Run alone on clean source: 25/100, then 16/100 after a rebuild, and
30/100 on a third binary. Under load (8 busy loops) 4/100. The gate's one green run was luck. Not in the baseline.

**Cause:** each `Sqlite` provider has its own id counter (`code/Sqlite.cs:30`, `private readonly sqlite.id.@this _id = new()`),
and each root app has its own provider. The ten "process" bits come from machine name and PID (`code/sqlite/id/this.cs`), so two
root apps in one OS process give the same id in the same millisecond. The class says the opposite: "Every row made in this
process gets its id from the one there is".

It is not the setup: a probe with plain inserts on `data`, 8 at a time, 20 rounds, no user database:

| The second writer | Inserts that failed |
|---|---|
| the same app | 0 of 160 |
| a sub app on the folder (shares the provider) | 0 of 160 |
| another root app on the folder | 57, 66, 58 of 160 (`ValueExists`) |

**How far it reaches:** production makes one root app per OS process (`Executor.cs`); the other `new app.@this(…)` sites pass a
maker. So today it is what the test does, standing in for a second process. Two real processes get different bits.

**Fix, tried:** one counter for the OS process (`static readonly`, and `Sqlite._id` at line 305): 0 of 100. Reverted. The
shape is the coder's to choose.

For the architect, not a finding: two real processes whose machine+PID agree modulo 1024 would collide the same way. That
follows from the id's design (plan, "a number of the process").

## 2. v27's two gaps: closed

| Line broken | Red |
|---|---|
| `Of`: the other-actor guard | `AGoalCalledInParallelOnAnotherActor_IsOnData` |
| `Running` returns the source as it got it | `AGoalItCallsOnAnotherActor_MayNameItToo`, both `ASetupGoalsStep_…`, `AnEventsWriteWhileItIsSetUp_IsPartOfIt(True)` |

## 3. End point 1, each part broken (db classes, 221 cases, green unbroken)

| Broken | Red |
|---|---|
| a new connection doesn't ask whether the file moved | 2 |
| a write doesn't ask | 13 |
| `begin` doesn't ask | 1 (`ItIsGone_BeforeATransaction_…`) |
| the save doesn't ask | 1 (`ItGoes_InATransaction_…`) |
| the old journal isn't emptied | 7 |
| a closed program's database is forgotten / not refused | 4 / 4 |
| Setup doesn't forget it | 1 |
| Setup reads marks of a gone file | 1 |
| the step isn't done again on the new file | 19 |
| a failed open doesn't mark the pool moved | 5 |
| the moved database is not ended / still entered | hang (`DatabaseMovedTests` never ends) |
| `Take`'s `if (_isMoved) throw` (`connection/list/this.cs:143`) | **none** |

- minor: that last line holds "nobody who comes after them gets it" only for a step already on the old database; nothing sees it
  go. What it changes is small (such a step would read old rows, which a read may).
- minor: the two hangs have no red name, since `DatabaseMovedTests` has no `[Timeout]` on most tests.

Points 2 and 3: broken in v27, unchanged. Point 4: `scratchdb/` is gone. The stubs' 20 red names are all in the baseline.
Coverage: `../v27/coverage.json`, the production code is the same. plang tests: run 8, by the brief.
