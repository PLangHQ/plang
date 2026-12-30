# db-stage1, runs 7 and 8: for the builder

Nothing to build in these runs: the builder isn't in them, and what the build says about data sources is run 9. What is new for it then:

| Words | Action |
|---|---|
| `create data source users/%user.id%, setup goal UserTables` | `db.source`: `Name`, `Setup`; `Path` and `Kind` when said |
| `set data source users/%user.id%` | `db.set`: `Name` |
| `delete data source users/%user.id%` | `db.remove`: `Name` (run 8) |
| `select * from products in data source data, write to %products%` | `db.select` with `Source`, and so for each db action |

- `Name` and `Source` are `db.name`: a text whose parts stand between slashes, a variable a part of its own. `user-%id%` is refused
  as the answer is read, with `DataSourceNameRefused`.
- `db.source` is a step of `Setup`; `db.set` never is one.
- `delete data source …` is `db.remove`, never `db.delete` (rows) nor `file.delete`. The question to the person is the action's own: no `ask`
  is written before it. A build could say what the run refuses: `data`, one with no setup goal, a step in `Setup` or a setup goal.
- The three actions have a `.description.md`, one line each. The decider's pins didn't move. Notes and examples come in run 9.
- Until then a build refuses a `create table` in a data source's setup goal.
