# security summary: db-stage1

**Version:** v9 (run 5 of stage 1, 50ffd8f04). v1 and v2 read the plan; v3 to v8 runs 1 to 4.

**What this is:** plang's database module. Run 5 adds `update`, `delete`, `upsert`, `query`, `execute`, `alter` and
`drop`, and a whole list or a form in `insert`, `update` and `upsert`.

**What was done:** read the run's C#, ran hostile SQL and rows through it, ran the db test classes. **PASS.** Open, all
low: 2 (unqualified pragma on a temp table), 5 (rows read ahead have no byte limit, run 7), 6 (REPLACE deletes and
cascades unseen), 7 (a sender chooses form or list). Details: `v9/result.md`, `../security-report.json`.

**Next:** tester. The architect has 6 and 7. At run 7: a byte limit, and triggers in a given file.

```plang
- update users with %form% where id=%id%, name=fullName
```
The field names and SQL are the step's; what is sent is only bound as values.
