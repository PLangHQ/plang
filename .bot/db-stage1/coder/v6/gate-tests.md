# The gate on cc5429cad

`heavy ./dev.sh full`: analyzers on, builds clean. It is the last commit with code; the ones after it hold the bench's rows
and reports.

| suite | total | failed | v5 |
|---|---|---|---|
| Modules | 7468 | 146 | 7378 / 146 |
| Types | 1221 | 0 | 1221 / 0 |
| Wire | 701 | 0 | 701 / 0 |
| Data | 1012 | 0 | 1012 / 0 |
| Generator | 205 | 0 | 205 / 0 |
| Runtime | 1658 | 0 | 1658 / 0 |

plang tests: 568 total, 542 pass, 0 fail, 25 stale (no `.pr`: they need the actions), 1 skipped. `full` ends with 1 for the
stale ones and the red stubs.

The C# reds by name, compared with `../baseline-failures.txt`: none new. 145 are the stubs that need an action, and
`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` was red before this branch's work. 90 tests more, all green,
in Modules. `surface_golden.txt` didn't move.
