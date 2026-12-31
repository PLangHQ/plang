# Run 4, the second round

The brief is `../../architect/plan/brief-run-4.md`, "The second round", points 31 to 33.

1. **31.** `[Implied]` on `Sql` in `select`, `insert` and `create`, said in `build-checks.md`, with a test of its own.
2. **32.** Measure an insert's step by its parts. What comes out the same at every step is worked out once, in the provider,
   which already holds the databases (pattern: the first asker loads it).
3. **33.** The test looks at what the reading leaves behind: the first answer's rows are all there, and one connection is out.
4. Bench rows, `./dev.sh full`, reports.

No new member on the locked core.
