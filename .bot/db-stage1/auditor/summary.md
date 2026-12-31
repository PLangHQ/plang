# db-stage1, auditor

**Version:** v36 (run 11).

**What this is:** stage 1 of the `db` module: SQLite in plang (`Setup`, the db actions, data sources, `table` and `row`).
The audit reads it whole against `architect/plan/start.md`, before docs and the merge into runtime2.

**What was done:** PASS, next docs. Probed where stage 1 meets the rest of plang (templates, files, encryption, loops,
stored `%…%` text, transaction SQL); ran the 45 `plan/db` plang tests. Three minor findings and notes for docs in
`v36/report.md`. No code changed.

**Left open:** a plang test for `create index on users, email` (the architect's); what `begin transaction` builds as (not
measured: the auditor had no llm key).

**Example** (finding 2):

```plang
- select * from users where id=%id%, write to %user%     / no return 1: %user.name% works, {{ user.name }} is empty
```
