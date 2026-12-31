# Run 1, round 4: the tester's findings (`tester/v3/result.md`)

Tests only, no production change. Pattern: a test asks through the door production uses; the settings are asked of SQLite itself.

1. `SqlAllowListTests`: every setting read back from SQLite (`sqlite3_db_config` and `sqlite3_limit` with -1).
2. `SqlAllowListTests`: statements run under the real `select`, `query` and `create`, those each does and those it may not.
3. `TableStepTests`: a list joining a table, at the end and at a position; one wrong row and none of it joins.
4. `TableTypeTests`: `!column` alone (walked and written), a column's type, `!random`, a column of a table with no rows.
5. `KeptFileTests`: `!count` on a csv that is gone answers the read's error.
6. `coder/baseline-failures.txt`, from `v1/baseline-tests.md` and `v1/gate-tests.md`.
7. Each new test is seen red with its part of the source broken, reverted at once.
8. `./dev.sh full` on the last commit.

Baseline: `../v3/gate-tests.md` (a9ce50f64; only `.bot/` has changed since).
