# security summary: db-stage1

**Version:** v8 (run 4 of stage 1, 785142983). v1 and v2 read the plan; v3 to v6 runs 1 and 2; v7 run 4's code.

**What this is:** plang's database module. Run 4 gives a program `Setup`, `db.create`, `db.insert` and `db.select` on its
own SQLite database.

**What was done:** since v7 only four C# tests were added (after tester v13); the builder had nothing to build. Ran the
database test classes. **PASS.** Open, all low: 2 (temp pragmas, run 5), 5 (rows read ahead have no byte limit, medium
once run 7 opens given files), 6 (`insert or replace` under `[Implied]` SQL). Details: `v8/result.md`, `v7/result.md`,
`../security-report.json`. semgrep isn't installed.

**Next:** auditor is not in this run (the brief); the branch goes on to run 5. There: `alter ... rename to plang_setup`
isn't named by SQLite; `query`'s pragmas and temp. At run 7: a byte limit before a data source can name a file.

```plang
- select * from users where id=%id%, return 1, write to %user%
```
`db.select(Sql="select * from users where id = @id limit 1", Value={id: %id%}, One=true)`: the value is bound, never
part of the SQL.
