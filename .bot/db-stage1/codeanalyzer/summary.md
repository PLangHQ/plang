# db-stage1: codeanalyzer summary

**Version:** v12 (run 4). **Verdict: PASS.** Judged `64c821a62`. Next: tester (and security). Full findings: `v12/report.md`.

## What this is

Run 4 of stage 1: a program gets a database of its own (`Setup`, `db.create`, `db.insert`, `db.select`).

## What was done

Checked v11's two renames and read both files whole. No source changed. No bench and no test run: only two local
names moved, and the coder's gate on a3566b988 covers the code.

## After the review (v11 to v12)

```csharp
value?.Get("id", context) is { } entry     // was: row
var path = At("/setup/Setup.goal");        // was: name
```

## For the architect

Root app bytes outside the band since run 3, which blocks the merge until a decision explains it; a second list in a
select; `create`'s lost warning. The database's own bench (decision 126, `plan/brief-bench.md`) isn't written: it wasn't
part of this task.
