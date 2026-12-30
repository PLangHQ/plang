# db-stage1: codeanalyzer summary

**Version:** v13 (run 4). **Verdict: PASS.** Judged `0e30ef3cb`. Next: tester. Full findings: `v13/report.md`.

## What this is

Run 4 of stage 1: a program gets a database of its own (`Setup`, `db.create`, `db.insert`, `db.select`).

## What was done

Tester v13 failed on three behaviours no test guarded. The coder added four tests and no production code. Each was
seen red by breaking what it guards, then reverted. No source committed.

## Code example

```
Setup step: insert a, insert b   ->  users has a and b   (with `Ends => action != null` only a)
```

## After the review (v12 to v13)

v12 passed; nothing of it was to be changed.

## For the architect

Root app bytes outside the band since run 3 block the merge until a decision explains them. Security's low (rows read
ahead have no byte limit) is open. The database's own bench (decision 126) wasn't part of this task.
