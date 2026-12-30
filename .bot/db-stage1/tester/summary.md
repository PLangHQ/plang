# tester summary: db-stage1

**Version:** v19 (run 6 of stage 1, judged at 18e6dc1b6). PASS.

**What this is:** plang's database module. Run 6: a build makes the app's tables in memory from `Setup`, checks every db
step's SQL on them, shows them to the writer, and writes in the `.pr` what a step touches.

**What was done:** ran the db C# tests and `plang --test` (no new red), broke the brief's points (each went red, bar 9, which
SQLite does itself, and 26, which no test can see), read the builder's `.pr` files. Details: `v19/result.md`,
`../test-report.json`.

**Open, all minor, none a bug today:** (1) no test holds `Properties.goal` handing the tables to the writer; (2) the
changed-Setup warning under `cache=skip`; (3) a unique index on an expression; (4) a column type with a line break.
`v19/result.md` has tests for 2 to 4.

**Next:** the architect.

```plang
- select everything from user where the age is larger than 10, write to %grown%
/ .pr: select * from users where age > @age   {"users": {"read": ["*"]}}
```
