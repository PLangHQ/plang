# db-stage1, coder: v35 (run 10, the codeanalyzer's round 1: whether a setup is done is each app's own answer)

Code: b95ff7bc4. The gate: `v35/gate-tests.md`. The review: `../codeanalyzer/v34/report.md`, in short in `v35/v34_review_summary.md`. What
run 10 itself did is under "Run 10, before this round" below; runs 1 to 9 are in this file's history and in `v1` to `v33`.

## What the developer sees

```plang
UserTables
- create table orders, columns: product(text)
- add column note to orders                      / new since the program last ran
- insert into orders, product="from setup"
```

When two apps in one process use the same database, and the second one's setup goal has a step more, that step runs now. Before, the second
app was told that the setup was done, because the first one's was. And `like '\%apple\%'` no longer warns that the step doesn't say it.

## What was done, by the review's findings

1. **Whether a setup is done is asked with the data source it is of:** `database.IsReady(source)` in `code/sqlite/this.cs`. The database is
   shared by the apps, the setup goal isn't. It keeps, weakly, each data source found done on it, by the one in the app's list
   (`source.Root`), not the one made for a user's values, which is made again for each user who comes after another.
   **What it costs:** one lookup once it is known, no marks read, no goal looked for. An app made for a request has its maker's data sources, so
   it has the answer from its first step. An app in a folder of its own, run again in one process, asks once each time it is born.
   A lent connection is ready for whoever is handed it.
2. **`TextNotSaid`** reads `\%` as `%`, in the step's text and in the SQL's.
3. **`BuiltGoalWalkTests` leaves `astepaddedbetween/running/` out:** what a run copied there isn't the repo's. The `.goal` is as it was, so its
   `.pr` needs no build. The folders still stay on disk after each run, some small files each, and git doesn't see them.
4. **`AModulesNotes_ReachTheWriter_Once`** in `PickListTests`: all of `db`'s `module.notes.md` is in the writer's message, once for two actions.

The handoff said that the SQL in the `.pr` keeps the `\` of `\%`. It doesn't, and rightly; the line is mended.

## Example

```csharp
// before: one answer for every app that comes to the database
if (!database.IsReady) await Ready(database, source, context);
// now: the answer for this app's data source
if (!database.IsReady(source)) await Ready(database, source, context);
```

## Tests

- `AStepAddedBetweenTwoAppsOfOneTest_RunsForTheSecond` (the step only writes a row, so no SQL would fail) and
  `OnceItIsDone_NobodyLooksForItsGoalAgain` (one user after another, and an app made for a request, with Setup's `.pr` gone).
- Broken on purpose, and each caught by its own test: ready for any data source; kept by the source made for a user; the template without
  the notes.
- New names: `source.Root`, `database.Ready(source)`. `IsReady` is a method now. No locked surface is touched.

## For the architect

- **The 18 KB of a root app's request that weren't found** (`v34/bytes.md`) read as noise between runs: in the codeanalyzer's row the request
  grew by 67 KB and the birth by 66. The reason for those belongs in the branch's decisions.
- From before, still open: the type list at a root app's birth; a data source whose step is taken out is there in the run, and the build
  doesn't know it; `TheNonce_IsRememberedForTheWindow` was red once, unexplained.
- The codeanalyzer's question, a `Source` that the step doesn't say, is yours or security's.

## Run 10, before this round (v34: 3d390114f, e789758fd)

`goal.IsCached` is one awaited member (183); the build refuses what the run refuses in a `create data source` (186); `SetupChanged` says what
is so for one that is changed; a request app's bytes in `v34/bytes.md`; the last plang tests, which the builder has built since.

## Next

The codeanalyzer.
