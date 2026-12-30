# db-stage1: codeanalyzer summary

**Version:** v25 (run 7, the end, second round). **Status: FAIL → coder.** Code `41b8105e9` (production `fafb06e11`).
Report: `v25/report.md`.

## What this is

A program has more than one database. Run 7's end: a database whose file is deleted or replaced while the program runs
does what a restart would, and no write answers success and is lost (decision 169).

## What was done (the review)

v24's findings are fixed; no member added to the locked core; the `db` bench holds except one row.

1. A step on a closed database: 180 → 213 KB. `Witness` and `Open` (`sqlite/medium/file.cs:48-65`) each look at the
   four places. Looking once gives 180.2 KB with the connection tests green (tried, reverted).
2. Small: `|| each.Value.IsAgain` (`Sqlite.cs:225`) is dead; "the program's own was there" is kept in `_closed` and
   `IsAgain`.

## Code example

```csharp
Witness(all, raw.SQLITE_OPEN_READWRITE, asker);             // looks at all four
var handle = Open(all, raw.SQLITE_OPEN_READWRITE, asker);   // looks at them again
```

## Next

The coder: 1 and 2. Then security, then the tester.
