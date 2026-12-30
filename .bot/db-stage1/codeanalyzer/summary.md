# db-stage1: codeanalyzer summary

**Version:** v11 (run 4). **Verdict: FAIL.** Judged `18bffa671`. Next: coder. Full findings: `v11/report.md`.

## What this is

Run 4 of stage 1: a program gets a database of its own (`Setup`, `db.create`, `db.insert`, `db.select`).

## What was done

Checked the coder's fixes for v10, probed how an insert answers, ran the bench's `db birth request` (rows in
`record.md`). No source changed.

## After the review (v10 to v11)

Fixed: `Setup/Setup.goal` runs; an insert that adds no row answers empty; the names v10 listed.

## For the coder

Two renames, no behaviour:

```csharp
// module/db/code/sqlite/this.cs:82 — holds the id's Data, not a row
value?.Get("id", context) is { } row
// goal/setup/this.cs:56 — a path, not a name
var name = At("/setup/Setup.goal");
```

## For the architect

Root app bytes outside the band since run 3; a second list in a select; `create`'s lost warning. The database's own
bench (decision 126, `plan/brief-bench.md`) isn't written: it wasn't part of this task.
