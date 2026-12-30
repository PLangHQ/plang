# db-stage1 — tester summary

**Version:** v14 (run 4 of stage 1, on d304f789c)

## What this is
Run 4 gives a program a database: `Setup`, `create`, `insert`, `select`. This judges its tests by breaking each point.

## What was done
**PASS.** v13 failed on three behaviours no test guarded; the coder added four tests, and each goes red under its
break. The points v13 had not broken (1, 14, 27, 31) are red too. No new red name; `plan/db` 18 pass, 0 fail.
Details: `v14/result.md`, `../test-report.json`.

## Code example
```
Setup step: insert a, insert b   ->  users has a and b   (with `Ends => action != null` only a)
```

## Next
Security has already passed v8 on this code. Open and minor: `ContainsInWords` uses lowercase words only.
