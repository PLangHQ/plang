# Run 1, round 5: the codeanalyzer's findings (`codeanalyzer/v4/report.md`)

Tests only. Pattern: one question, one answer, on the element: each list says what its action may do.

1. The three rows in `WhatAnActionIsNotFor_ItsListRefuses`, as the report gives them.
2. The gap has come back once, statement by statement. So one test asks each list about every code SQLite has, and some it
   hasn't yet, in the program's own database, in temp and with none said: exactly what is named is allowed.
3. `untouched` becomes `stream`.
4. Seen red with the three breaks in, reverted at once.
5. `./dev.sh full` on the last commit. Baseline: `../baseline-failures.txt`, `../v4/gate-tests.md`.
