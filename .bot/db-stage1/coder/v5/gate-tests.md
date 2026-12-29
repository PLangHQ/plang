# The gate on f48bd6aa9

`heavy ./dev.sh full`: analyzers on, builds clean.

| suite | total | failed | v4 |
|---|---|---|---|
| Modules | 7378 | 146 | 7363 / 146 |
| Types | 1221 | 0 | 1221 / 0 |
| Wire | 701 | 0 | 701 / 0 |
| Data | 1012 | 0 | 1012 / 0 |
| Generator | 205 | 0 | 205 / 0 |
| Runtime | 1658 | 0 | 1658 / 0 |

plang tests: 568 total, 542 pass, 0 fail, 25 stale (all in `test/plan/db/`, runs 2 and 3), 1 skipped. `full` ends with 1 for
the stale ones and the red stubs.

The C# reds by name, compared with `../baseline-failures.txt`: none new. 145 are the stubs of runs 2 and 3, each
"Not implemented", and `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` was red before this branch's work.
15 tests more, all green, in Modules.
