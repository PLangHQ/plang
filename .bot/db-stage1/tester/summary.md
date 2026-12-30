# db-stage1 — tester summary

**Version:** v8 (run 2 of stage 1, on e1778a620; code 42b6bb0f9)

## What this is
Run 2 of the db plan: SQLite gives rows (one holder a connection, a database in a file, values, kept statements, rows
read when asked for, stopping, one writer). This judges its tests by breaking each point.

## What was done
**PASS.** v7 failed on the tests: two false greens and unguarded behaviours. All nine findings are closed, each red with
its break put in again. The points v7 hadn't broken are red too. No production fault, no new red name. Coverage, the
full run and the bench weren't run here. Details: `v8/result.md`, `../test-report.json`.

## Code example
A break that changes nothing proves nothing: `CreateRange` over an `ImmutableDictionary` hands back the same one.
```csharp
// no break: the rows still share it
ImmutableDictionary.CreateRange(StringComparer.OrdinalIgnoreCase, _index)
// a break: a copy a row
_index.Aggregate(ImmutableDictionary.Create<string, int>(StringComparer.OrdinalIgnoreCase), (own, at) => own.Add(at.Key, at.Value))
```

## After review (v7 → v8)
The coder measures a row by what the test's thread makes (was: the whole process's memory, which read 0), made the
folder before "never made by a read", and added a test each for the stop, the rollback, the writer's turn and the csv.

## Next
The architect. Nothing open for the coder from the tester; codeanalyzer v8's naming nit stands for its next change there.
