# tester v8: run 2 of stage 1, after the coder's fixes to v7

Judge e1778a620. Production is the same as v7's (42b6bb0f9); only tests and `.bot` changed.

1. Don't repeat the coder's full run (`coder/v8/gate-tests.md`). Run the Sql classes and `TableTypeTests` here.
2. Re-run the breaks behind v7's findings 1-9: each must be red now.
3. Break what v7 didn't: values in and out (point 4), WAL, the owner's folder, an error kept on a row, a kept
   statement's columns and which one is evicted.
4. Revert every break, rebuild, run green.
