# v35: run 10, round 2

Code `e06747226`, the delta since v34's `6339f6f81`. **CLEAN → security.**

Patterns: pattern 11 (the first asker loads it, and the answer is the asker's own) and pattern 12 (one question, one
answer, on the element). `database.IsReady(source)` follows both.

## v34's findings

| # | Finding | Now |
|---|---|---|
| 1 | Readiness kept on a database that apps share (blocked) | Fixed. Kept per data source (`code/sqlite/this.cs:86-95`), by `source.Root`, weakly. A step still costs one lookup |
| 2 | False `TextNotSaid` for `\%` | Fixed, with two test rows |
| 3 | Built files left under `running/` | Fixed: the walk leaves that folder out, and the builder took out the `delete` step and rebuilt the `.pr` |
| 4 | No test held the module notes in the writer's prompt | Fixed: `AModulesNotes_ReachTheWriter_Once` |

## Checked for finding 1

- `source.Root` is the one in the app's list, also for one made for a user's values and for a setup's `Copy()`.
- `create data source` that replaces one makes a new object, so the new one reads the marks again.
- A database that was deleted or moved is a new instance with an empty table, as `_isReady` was false before.
- A lent connection is ready by `IsLent`, as before.
- **Mutation** (announced, reverted): with `IsReady` answering for any data source,
  `AStepAddedBetweenTwoAppsOfOneTest_RunsForTheSecond` is red, 52 of 53.

## Ran (planghost)

`DataSourceSetupTests` 53/53, `BuiltGoalWalkTests` 1/1, `PickListTests` 9/9, `plang --test.list=plan/db/module/db/setup`
6/6. Not the full suite: the coder's gate on b95ff7bc4 stands (3 known reds in C#, plang 586 pass and 1 skipped).

## Bench

Not run. The delta is on a db step's path and one field on a data source. Neither `birth` nor `request` reaches a
database, and the store doesn't use this class. v34's row stands.

## Passes, with a note

- `BuiltGoalWalkTests.cs:15` names one test's folder in the walk. Fine while it is the only test that copies an app.
- `running/` still grows by a few small files each run, which git doesn't see.

## For the architect (unchanged)

- Nothing in code holds a `Source` to the step's words; only the teaching does (v34, the builder's point 2).
- The reason for run 10's bytes (`coder/v34/bytes.md`) belongs in the branch's decisions.
