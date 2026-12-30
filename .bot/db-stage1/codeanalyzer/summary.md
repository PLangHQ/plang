# db-stage1: codeanalyzer summary

**Version:** v24 (run 7, the end). **Status: FAIL → coder.** Code `761d3a40c` (production `fac439302`).
Report: `v24/report.md`.

## What this is

A program has more than one database. Run 7's end: a database whose file is deleted or replaced while the program runs
does what a restart would, and no write answers success and is lost (decision 169). And a cache key that can't name its
database is no key.

## What was done (the review)

The key fix holds, no member added to the locked core, a select's time unmoved. Two holes in 169, both run:

1. Replaced while a statement runs: `Same` (`sqlite/connection/list/this.cs:80`) gives up after 20 ms and opens beside
   the old `-wal`. The next insert answers ok and is gone after a restart. Proposed fix: a connection per file that only
   answers "has it moved".
2. `data` closed (over 64 open) after a second start, then deleted: `_made` (`Sqlite.cs:29`) was never written, so an
   empty file is left and the error points at a user's database.

Smaller: four guards no test needs, 0.2 KB a step from `On`'s closures, three names/braces. For the architect: `cp` of
a backup over the file isn't seen; only a move is.

## Code example

```csharp
for (var turn = 0; turn < Turns; turn++)
{
    ...
    if (other.IsMoved(TimeSpan.Zero) is not { } isMoved) continue;   // busy: no answer
}
// nobody answered in 20 turns: it goes on and opens the file
```

## Next

The coder: 1 and 2, each test seen red first. Then security, then the tester.
