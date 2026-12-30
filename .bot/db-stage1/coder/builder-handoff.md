# db-stage1, run 7: for the builder

Nothing to build in this run: the builder isn't in it, and what the build says about data sources is run 8. What is new for it then:

| Words | Action |
|---|---|
| `create data source users/%user.id%, setup goal UserTables` | `db.source`: `Name`, `Setup`; `Path` and `Kind` when said |
| `set data source users/%user.id%` | `db.set`: `Name` |
| `select * from products in data source data, write to %products%` | `db.select` with `Source`, and so for each db action |

- `Name` and `Source` are `db.name`: a text whose parts stand between slashes, a variable a part of its own. `user-%id%` is refused
  as the answer is read, with `DataSourceNameRefused`.
- `db.source` is a step of `Setup`; `db.set` never is one.
- The two actions have a `.description.md`, one line each. The decider's pins didn't move. Notes and examples come in run 8.
- Until then a build refuses a `create table` in a data source's setup goal.
