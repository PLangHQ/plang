# db-stage1 — tester summary

**Version:** v5 (run 1 of stage 1, on 9ce445f80)

## What this is
Run 1 of the db plan: SQLite opened with a list of what each statement may do, and `table` as a kind of list. This judges its tests.

## What was done
**PASS.** v3 failed the tests (connection settings, allow lists, a list joining a table, `!column` unguarded). The coder added tests, and each of those breaks now goes red. No production change since v3. Details: `v5/result.md`, `../test-report.json`.

## Code example
```csharp
// v3: passed with extensions on or off
await (await connection.Run("select load_extension('x')", all)).IsFailure();
// now: asks SQLite what the setting is (-1 reads it)
raw.sqlite3_db_config(handle, code, -1, out int now)
```

## Next
Run 2. Two minor gaps to take in: error keys unasserted, and `query`'s pragma names not swept. Security has already passed this code (`../security/v4`).
