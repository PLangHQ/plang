# db-stage1 — tester summary

**Version:** v3 (run 1 of stage 1, on 28c9a0c59)

## What this is
Run 1 of the db plan: SQLite opened with a list of what each statement may do, and `table` as a kind of list. This judges its tests.

## What was done
**FAIL, tests only.** The test bodies check what their comments say. Mutations show the connection's settings, the allow lists' contents, a list joining a table, `!column` and `!random` unguarded. Details: `v3/result.md`, `../test-report.json`. Findings 1 to 4 are the ones to fix.

## Code example
```csharp
// today: passes with extensions on or off
await (await connection.Run("select load_extension('x')", all)).IsFailure();
// guards the setting (a suggestion, not run)
raw.sqlite3_db_config(Handle(connection), raw.SQLITE_DBCONFIG_ENABLE_LOAD_EXTENSION, -1, out var on);
await Assert.That(on).IsEqualTo(0);
```

## Next
Coder adds the tests; no source change asked.
