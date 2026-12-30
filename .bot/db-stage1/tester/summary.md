# db-stage1 — tester summary

**Version:** v7 (run 2 of stage 1, on 1ee9c210e; code 42b6bb0f9)

## What this is
Run 2 of the db plan: SQLite gives rows (one holder a connection, a database in a file, values, kept statements, rows
read when asked for, stopping, one writer). This judges its tests by breaking each point.

## What was done
**FAIL, tests only.** No production fault found. The weight pin of row 19f measures 0 B, and the "isn't made by a read"
test can't fail. No test holds: the progress handler over `interrupt`, `begin`/`rollback` reading what is open, the
writer's turn, a csv's short record and lone `\r`. Details and fixes: `v7/result.md`; probe tests, seen red and green:
`v7/ProbeTests.cs.txt`, `v7/MoreProbes.cs.txt`; `../test-report.json`.

## Code example
```csharp
// reads 0: the turn before's rows are freed between the two readings
var before = GC.GetTotalMemory(true); var rows = make(); least = Math.Min(least, GC.GetTotalMemory(true) - before);
// reads 494: every one made is kept, and the bound has a floor
kept.Add(Made()); ... await Assert.That(each).IsBetween(200, 710);
```

## Next
Coder: findings 1–6. 7–9 are minor. Then tester again, on those only.
