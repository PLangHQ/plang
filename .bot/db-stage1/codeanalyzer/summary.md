# db-stage1 — codeanalyzer summary

**Version:** v3. **Verdict: PASS** for run 1 of stage 1. Judged `ef2e939bd`. Full findings: `v3/report.md`.

## What this is

Run 1 of stage 1 of the db module: SQLite opened with a list of what each statement may do, and `table` made a kind of
`list` (what a csv is, and what a select will answer).

## What was done

v1 failed on an `or` inside an `or` answering no rows. v2 asked whether `list.Of` may be `internal`, since `or` could only
imitate it; the answer was yes (decision 98). v3 checked the change: `or` answers as `where` does, and `and`, `or` and a
comparison give the same type.

```csharp
var answer = rows.Of(kept.ToImmutable(), context);
return await answer.Type.Create(answer, context);
```

## Next

- Security and the tester look at all of run 1, then runs 2 and 3.
- Run 2 fixes the pooled connection disposed twice (in `brief-run-2.md`).
