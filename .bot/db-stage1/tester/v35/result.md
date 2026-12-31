# tester v35: run 10 of db-stage1 (judged at 4c2a67e92): PASS

Pattern: one question, one answer (`goal.IsCached`, 183).

## Broken (planghost, `KeptStepTests`, 9 tests)

| Break in `goal/this.cs` `IsCached` | Red |
|---|---|
| `MUT=1`: a saved step that no longer holds isn't opened | 5 of 9 |
| `MUT=2`: sub-goals aren't asked once the answer is already no (mine: a sub-goal's old SQL would run without a word) | 1 of 9, `AskedWhetherItIsCached_AGoalOpensWhatNoLongerHolds_InThoseUnderItToo` |

`MUT=0` and the reverted tree: 0 red. The tests that guard point 1 are Wire's, not db's, so no db class was run.
Point 4: not broken. Run 10 made nothing lazy (`coder/v34/bytes.md`; no such change in the diff).

## Read

- **New plang tests** (`.goal` and `.pr`): each would go red with the wrong SQL.
  - `contains` for starts/ends: counts 2, not 1. `%name%` = `50%` with `like`: "500 grams" comes too.
  - `not (…)`: the row with no name drops, and each count is off by one.
  - `lower()` in SQL alone: `Þórður` finds nothing. (`José` alone would pass: é is small already.)
  - `ItAsksFirst`: with no question, `%stopped%` is never set. The `.pr` has `channel.set` on `input` and no `ask`.
- 2: `WhatTheRunRefuses_TheBuildRefuses_InTheSameWords` compares the build's words with the run's, 4 cases, and that
  no store is made.
- 3: `AChangedStep_SaysWhatItIs_AndItsDatabaseStaysWhereItWas` checks both databases' rows; the warning's words are asserted.
- 6: a rename.
- `BuiltGoalWalkTests`: `Old`/`IsOld` are gone, so the five rebuilt `.pr` are walked like any other. The event `.pr`
  rebuilds bind narrower than before (`module.variable.set.on.start`, `module.file.read.on.start`), as their words say.

## Counts (not rerun)

Coder's `./dev.sh full` on b95ff7bc4:

| Suite | Total | Red |
|---|---|---|
| Modules | 8,155 | 3: `TheSameTransactionDeletesAll_EveryRowIsStillThere`, `TheSameTransactionUpdatesAll_TheRowsAreAsTheyWere`, `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` |
| Types / Wire / Data / Generator / Runtime | 1,223 / 706 / 1,024 / 205 / 1,638 | 0 |
| plang | 587 | 0 (586 pass, 1 skipped `DurationPartsAndCompare`, 0 stale) |

All three reds are in the baseline. After b95ff7bc4 only `AStepAddedBetween`'s goal and `.pr` changed; the builder ran
the setup tests (6 of 6, twice) and `BuiltGoalWalkTests` (1 of 1).

## Open, not a test fault

Security 20: nothing in code holds `Source` to the step's words, so no test can. A wrong `Source` writes to the
program's own database without a word. The architect or coder decides.

## Time

About 13 minutes. The three test runs took under a minute of work but some 9 minutes in all, waiting in `heavy`.
Two builds: one with the breaks, one to put the binaries back. No coverage run (187).
