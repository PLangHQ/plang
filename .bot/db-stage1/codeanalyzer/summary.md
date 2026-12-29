# db-stage1 — codeanalyzer summary

**Version:** v1. **Verdict: FAIL, fix: coder.** Judged `440ef7a83`. Full findings: `v1/report.md`.

## What this is

Run 1 of stage 1 of the db module: SQLite opened with a list of what each statement may do, and `table` made a kind of
`list` (what a csv is, and what a select will answer).

## What was found

1. **Blocking.** `or` inside `or` answers no rows, on plain lists and tables, with no error. `where/condition/or/this.cs`
   copies the list to keep its kind, and the outer `or` matches rows by reference.
2. `table.Write(IWriter)` is redundant (deletion test green) and names `t.a` where a list names `t[0].a`.
3. `set %t.a% = …` is refused as a list index error.
4. Small: a connection that SQLite won't shut reports "code 0"; a double dispose can share a connection; two creative
   names; one repeated lookup; a stale doc comment; `orders.csv` left untracked.

The builder's part is fine. Bench is within band.

## Code example

```csharp
// now: a deep copy, and the outer `or` no longer knows the rows
if (rows.Copy() is not List kept || ReferenceEquals(kept, rows)) …
// proposed (needs the architect's yes to reach Of): the list's own door, rows shared
return await Answer(kept rows) through list.Of, as Where does
```

## Next

Coder fixes 1 to 3, with a nested-`or` test on a plain list and a table seen red first. Then codeanalyzer again.
