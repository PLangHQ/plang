# security v13: db-stage1, run 7's end

**Verdict: PASS.** Code judged: `916ce4f90`. Next: auditor is not in this run (brief-run-7); back to the architect.

- `git diff 2ee40b872..916ce4f90` outside `.bot/`: `DataSourceSetupTests.cs` and `DataSourceStackTests.cs` only. v12 stands.
- A temporary probe (6 cases, removed): user 6's database with a hostile trigger or view, put in user 5's place while
  the program runs, then an `insert` by user 5.

| In the file | Answer |
|---|---|
| trigger: delete from `plang_setup` | `SqlRefused`, rolled back |
| trigger: update `plang_setup` | `SqlInvalid`, rolled back |
| trigger: delete from another table (`log`) | `SqlRefused`, rolled back |
| trigger: `load_extension` | `SqlRefused`, rolled back |
| trigger: `snowflake()` | `SqlInvalid`, rolled back |
| view over `plang_setup` | insert ok, select from the view `SqlRefused` |

The reopened file is held to the same list as a first open. Marks and user 6's own file are untouched.

- `Part`'s error: v12 read it; `ACachedStep_WhoseDataSourceCantBeTold_HasNoKey` tests it (read, not run again here).
- Not run: the full C# sweep, `plang --test`, semgrep (not installed).
- 14 (low) stays open, for the architect. Older lows: 2, 6, 7, 8, 9, 12, 13.
