# tester summary: db-stage1

**Version:** v17 (run 5 of stage 1, judged at e7d62bc44). PASS.

**What this is:** plang's database module. Run 5 adds `update`, `delete`, `upsert`, `query`, `execute`, `alter` and `drop`,
and a whole list or a form in `insert`, `update` and `upsert`.

**What was done:** reran the db C# tests and `plan/db`, broke the brief's points (each went red in its own test), read the
built steps, measured coverage. Details: `v17/result.md`, `../test-report.json`.

**Open, both minor:** (1) no test drops a self-pointing table, so the warning's "other than itself" is unguarded (coder);
(2) `write to %ids%` of a list insert and `write to %id%` of a form have no plang step (builder).

**Next:** the architect.

```plang
- insert %products% into products, name=title, price, store=%store.id%, write to %ids%
```
