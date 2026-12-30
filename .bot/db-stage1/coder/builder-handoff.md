# db-stage1, runs 7 to 9: for the builder (run 10)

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

## What the build does now

- **The writer is shown every data source's tables,** under `in data source X:`, X as Setup writes it. With `data` alone the message is as it
  was. One with no setup goal says `its tables aren't known here`.
- **It refuses,** and the message says what to write:

| Key | When |
|---|---|
| `DataSourceUnfit` | the SQL doesn't fit the data source the step is surely on, and fits another |
| `DataSourceNotFound` | there is no such data source |
| `DataSourceNameRefused` | a name that can't be one, or a name with a variable and a path |
| `OutsideSetup`, `SetInSetup`, `RemoveInSetup`, `RemoveRefused`, `SetupOutside` | as the run says them |
| `SetupStepRefused`, `SetupVariable` | in a setup goal: a step with no db action, or a variable that isn't in the data source's name |
| `JoinRefused` | a join with `using (…)` or `natural`: write `on` |
| `LikeVariable` | `like '%apple%'` in the step's own words: the programmer's to mend, so the llm isn't asked |

- **It warns:** `DataSourceUnsaid` (the SQL fits more than one, and the step says none), `DataSourceUnchecked` (its tables aren't known).
- Worth teaching: a join is written with `on`; `in data source X` becomes `Source`.

## Old `.pr` files

Five hold a default for an option that is gone, and want building: `test/module/on/event/basic`, `test/module/on/event/override`, and
`HandlePermissionDenied` under `test/plan/permission-gate/module/permission/give/{day,once,run}/A`. When they are built, `Old` in
`BuiltGoalWalkTests` goes.
