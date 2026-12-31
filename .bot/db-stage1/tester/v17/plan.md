# tester v17: run 5 of stage 1 (e7d62bc44)

1. Read the brief, the builder's and the coder's reports, the run's C# and tests.
2. Build; run the db C# tests and `plang --test --test.list=plan/db`. The gate (coder v17, 74d605da5) stands for the whole
   suite: only `.bot/` changed after it.
3. Break the brief's numbered points in batches; each must turn a db test red. Revert after every batch.
4. Read the built `.pr` steps against their words, and the goals' asserts.
5. Coverage of the run's C# files from the db tests.
