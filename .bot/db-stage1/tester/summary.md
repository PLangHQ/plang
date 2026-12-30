# db-stage1 — tester summary

**Version:** v13 (run 4 of stage 1, on aebbc4418)

## What this is
Run 4 gives a program a database: `Setup`, `create`, `insert`, `select`. This judges its tests by breaking each point.

## What was done
**FAIL, tests only, fix: coder.** No new red name; `plan/db` 18 pass, 0 fail; the built `.pr` files are right. Nearly
every numbered point goes red when broken. Three don't: which action marks a Setup step (major), that a build runs no
Setup, and that a returned connection undoes its transaction. Details: `v13/result.md`, `../test-report.json`.

## Code example
The missing test for the first:
```
Setup step: insert a, insert b   ->  users has a and b   (with `Ends => action != null` only a)
```

## Next
The coder adds the three tests. Then security, which passed v7 before this review.
