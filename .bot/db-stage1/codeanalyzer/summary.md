# db-stage1 — codeanalyzer summary

**Version:** v4. **Verdict: FAIL, tests only.** Judged `ac3ba128f`. Full findings: `v4/report.md`. Next: coder, then tester.

## What this is

Run 1 of stage 1 of the db module: SQLite opened with a list of what each statement may do, and `table` made a kind of
`list` (what a csv is, and what a select will answer).

## What was done

v1 failed on an `or` inside an `or` answering no rows. v3 passed the fix (`or` answers through `list.Of`, decision 98).
v4 reviewed the coder's round 4, the tests the tester asked for. No production line changed. Three refusals are still
unguarded; each of these rows was tried (green as is, red with the source broken):

```csharp
[Arguments("create", "create trigger t after insert on users begin select 1; end", "create the trigger t")]
[Arguments("create", "create table copy as select name from users", "select")]
[Arguments("select", "select count(*) from sqlite_temp_master", "read sqlite_temp_master")]
```

Nit: `TableTypeTests.cs:147`, `untouched` → `stream`.

## Tracked elsewhere

`select count(*)` counts a temp table's rows, since SQLite names no database for a read of no column: security v3
finding 2, to be fixed with events. A connection disposed twice is run 2's.
