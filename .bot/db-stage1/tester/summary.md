# db-stage1 — tester summary

**Version:** v9 (run 3 of stage 1, on 23baf8041)

## What this is
Run 3 of the db plan: a table's row is a type of its own, `row`, over `dict`, and a table keeps each row as an array of
its values. This judges its tests by breaking each point.

## What was done
**PASS.** No red name outside the baseline; plang 550 pass, 0 fail. Each point the brief names goes red when broken, and
four row goals go red against broken code. Two minor gaps: a csv with two headers of one name has no test, and no test
runs a foreach over a table (one test's name says it does). Details: `v9/result.md`, `../test-report.json`.

## Code example
The missing test, on the code that places a csv field:
```
read "a,A,b\n1,2,3" as a table  ->  columns a (= 2) and b (= 3)
```

## After review (v8 → v9)
v8 passed with nothing open.

## Next
The architect. The two gaps are for the coder whenever the files are next open.
