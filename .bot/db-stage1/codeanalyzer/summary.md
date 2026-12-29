# db-stage1 — codeanalyzer summary

**Version:** v5. **Verdict: PASS.** Judged `4567f81df`. Next: the tester. Full findings: `v5/report.md`.

## What this is

Run 1 of stage 1 of the db module: SQLite opened with a list of what each statement may do, and `table` made a kind of
`list` (what a csv is, and what a select will answer).

## What was done

v1 failed on an `or` inside an `or` answering no rows. v3 passed the fix (`or` answers through `list.Of`, decision 98).
v4 failed on three unguarded refusals. v5: the coder added the rows and a test over every action code; broken source
turns them red. No production line changed since v3.

```csharp
var allowed = Enumerable.Range(0, 64).Select(code => new allow.act.@this(code, name, "upper", database)).Where(list.Allows);
```

## Open, not blocking

No test pins which pragma names `query` allows (adding `journal_mode` is red nowhere). For run 2.

## Tracked elsewhere

`select count(*)` counts a temp table's rows (security v3 finding 2, for the events). A connection disposed twice is
run 2's.
