# db-stage1 — codeanalyzer summary

**Version:** v6 (run 2). **Verdict: FAIL.** Judged `db0804d65`. Next: the coder. Full findings: `v6/report.md`.

## What this is

Run 2 of stage 1 of the db module: C# hands SQLite a statement, its values and its list, and gets a `table` whose rows
are read when they're asked for. Statements are kept, a database can be a file, and the bench measures it all.

## What was done

Two blocking findings, both shown with a throwaway test:

1. TEXT is read with `sqlite3_column_blob`, so a UTF-16 database gives garbled text with no error
   (`statement/column/this.cs`, `written.cs`).
2. The row maker a kept statement holds keeps the last row's values (`table/row/this.cs`).

```csharp
raw.sqlite3_column_text(statement, at);               // converts to UTF-8 (probed, a zero byte stays)
var bytes = raw.sqlite3_column_blob(statement, at);
```

Six non-blocking notes and two questions for the architect are in the report. No member of `list` reads its rows other
than through `Held`. The db bench matches the coder's row.
