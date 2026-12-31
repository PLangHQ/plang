# The gate on df7c80b69

`heavy ./dev.sh full`: analyzers on, builds clean.

| suite | total | failed | v1 |
|---|---|---|---|
| Modules | 7318 | 146 | 7306 / 146 |
| Types | 1221 | 0 | 1221 / 0 |
| Wire | 701 | 0 | 701 / 0 |
| Data | 1006 | 0 | 1006 / 0 |
| Generator | 205 | 0 | 205 / 0 |
| Runtime | 1658 | 0 | 1658 / 0 |

plang tests: 568 total, 542 pass, 0 fail, 25 stale (runs 2 and 3, not built yet), 1 skipped.

The reds are v1's, name for name (`../v1/gate-tests.md`): 145 stubs of runs 2 and 3, and
`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red before this branch's work.
