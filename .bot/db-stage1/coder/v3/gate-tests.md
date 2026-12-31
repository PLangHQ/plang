# The gate on a9ce50f64

`heavy ./dev.sh full`: analyzers on, builds clean.

| suite | total | failed | v2 |
|---|---|---|---|
| Modules | 7321 | 146 | 7318 / 146 |
| Types | 1221 | 0 | 1221 / 0 |
| Wire | 701 | 0 | 701 / 0 |
| Data | 1006 | 0 | 1006 / 0 |
| Generator | 205 | 0 | 205 / 0 |
| Runtime | 1658 | 0 | 1658 / 0 |

plang tests: 568 total, 542 pass, 0 fail, 25 stale (all in `test/plan/db/`, runs 2 and 3), 1 skipped.

The C# reds are v1's, name for name (`../v1/gate-tests.md`, compared with a diff): 145 stubs of runs 2 and 3, and
`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red before this branch's work. Modules has three tests more.
`surface_golden.txt` didn't move, and its test is green (Wire).
