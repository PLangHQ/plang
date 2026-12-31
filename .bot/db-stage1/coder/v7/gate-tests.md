# The gate on 42b6bb0f9

`heavy ./dev.sh full`: analyzers on, builds clean. The last commit with code.

| suite | total | failed | v6 |
|---|---|---|---|
| Modules | 7474 | 146 | 7468 / 146 |
| Types | 1221 | 0 | 1221 / 0 |
| Wire | 701 | 0 | 701 / 0 |
| Data | 1012 | 0 | 1012 / 0 |
| Generator | 205 | 0 | 205 / 0 |
| Runtime | 1658 | 0 | 1658 / 0 |

plang tests: 568 total, 542 pass, 0 fail, 25 stale (they need the actions), 1 skipped.

The C# reds by name, compared with `../baseline-failures.txt`: none new. 145 stubs that need an action, and
`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, older than the branch. `surface_golden.txt` didn't move.
