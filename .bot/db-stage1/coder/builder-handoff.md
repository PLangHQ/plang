# db-stage1, runs 7 to 12: for the builder (the end of run 12)

## New at the end of run 12

- **SQL that begins or ends a transaction, in any db action, ends in** `SqlRefused`: `There are no transactions yet: each step is saved by itself. Take the
  transaction out of the step.` It's the same when it's the first of a step's actions (`db.execute(Sql="begin transaction"); db.insert(…)`), with
  `Source="data"`, and in a goal with a `set data source`.
- **The llm reads that message too, when it's asked again,** and it says to take the transaction out. That is the programmer's to do, so the
  teaching has to say that the answer stays as it was (your point 4). Look for it when you measure: an answer that drops the `begin transaction` the
  second time builds with no word.
- An app with no `Setup.goal` is told that first. So measure in an app that has one.
- A `/` or a `%` beside a data source's name makes it another: `shop/main` doesn't say `shop`, `%data%` doesn't say `data`.
- No teaching was changed.

## New in run 12

- **A data source's name has to stand in the step as whole words** (point 6): `Source="data"` for `in the database` ends in `NotCovered`, and so for
  `í gagnagrunninum`.
- No teaching was changed.

## New in run 11

- **`NotCovered` now refuses a data source's name the step doesn't say,** in `Source` of any db action and in `Name` of `create`, `set` and
  `delete data source`: `your answer writes "shop", which the step doesn't — leave out what the step doesn't give`. A `Source=data` added after
  `DataSourceUnfit`, as in run 10's five steps, stops here (point 7).
- A name is judged whole, in any case: a step's `users/%user.id%` is answered as it's written.
- After the merge no plang test was stale (point 6; the count is in `v36/gate-tests.md`).
- `pick_golden.json` is made again with the merge. The answers recorded in it are the same on both sides.
- No teaching was changed.

## The words

| Words | Action |
|---|---|
| `create data source users/%user.id%, setup goal UserTables` | `db.source`: `Name`, `Setup`; `Path` and `Kind` when said |
| `set data source users/%user.id%` | `db.set`: `Name` |
| `delete data source users/%user.id%` | `db.remove`: `Name` |
| `select * from products in data source data, write to %products%` | `db.select` with `Source`, and so for each db action |

- `Name` and `Source` are `db.name`: a text whose parts stand between slashes, a variable a part of its own. `user-%id%` is refused
  as the answer is read, with `DataSourceNameRefused`.
- `delete data source …` is `db.remove`, never `db.delete` (rows) nor `file.delete`. The question to the person is the action's own: no `ask`
  is written before it.
- The three actions have a `.description.md`, one line each, and no notes or examples.

## What the build does

- **The writer is shown every data source's tables,** under `in data source X:`, X as Setup writes it. With `data` alone the message is as it
  was. One with no setup goal says `its tables aren't known here`.
- **It refuses,** and the message says what to write:

| Key | When |
|---|---|
| `NotCovered` | a data source's name, or any other text, that the step doesn't say |
| `DataSourceUnfit` | the SQL doesn't fit the data source the step is surely on, and fits another |
| `DataSourceNotFound` | there is no such data source |
| `DataSourceNameRefused` | a name that can't be one, or a name with a variable and a path |
| `OutsideSetup`, `SetInSetup`, `RemoveInSetup`, `RemoveRefused`, `SetupOutside` | as the run says them |
| `SetupStepRefused`, `SetupVariable` | in a setup goal: a step with no db action, or a variable that isn't in the data source's name |
| `JoinRefused` | a join with `using (…)` or `natural`: write `on` |
| `PermissionDenied`, `DataSourcePathRefused`, `DataSourceValueRefused`, `GoalNameClimbs` | a `create data source` whose path is in an app's stores or is no file, whose name is too long, or whose setup goal is named with `..` |
| `LikeVariable` | `like '%apple%'` in the step's own words: the programmer's to mend, so the llm isn't asked |

- **It warns:** `DataSourceUnsaid` (the SQL fits more than one, and the step says none), `DataSourceUnchecked` (its tables aren't known).
- `SetupChanged` for a changed `create data source` says that the data source is as the step says from the next start, and never to write a
  new step.
