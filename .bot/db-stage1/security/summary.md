# security summary: db-stage1

**Version:** v7 (run 4 of stage 1, 5fdba9d95). v1 and v2 read the plan; v3 to v6 runs 1 and 2.

**What this is:** plang's database module. Run 4 gives a program `Setup`, `db.create`, `db.insert` and `db.select` on its
own SQLite database.

**What was done:** read the actions, the provider, the connection, pool, authorizer lists, Setup and the frame changes, and
probed the marks table and the five-second read through the real actions. **PASS.** Finding 4 (stale read) is fixed by 112.
Open, all low: 2 (temp pragmas, run 5), 5 (rows read ahead have no byte limit, medium once run 7 opens given files),
6 (`insert or replace` under `[Implied]` SQL). Details: `v7/result.md`, `../security-report.json`. semgrep isn't installed.

**Next:** tester. At run 5: `alter ... rename to plang_setup` isn't named by SQLite; `query`'s pragmas and temp.
At run 7: a byte limit before a data source can name a file.

```plang
- select * from users where id=%id%, return 1, write to %user%
```
`db.select(Sql="select * from users where id = @id limit 1", Value={id: %id%}, One=true)`: the value is bound, never
part of the SQL.
