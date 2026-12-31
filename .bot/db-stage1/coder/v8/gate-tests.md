# The gate on 93e6935e5

`heavy ./dev.sh full`: analyzers on, builds clean. The last commit with tests; production is `42b6bb0f9`'s.

| suite | total | failed | v7 |
|---|---|---|---|
| Modules | 7484 | 146 | 7474 / 146 |
| Types | 1221 | 0 | 1221 / 0 |
| Wire | 701 | 0 | 701 / 0 |
| Data | 1017 | 0 | 1012 / 0 |
| Generator | 205 | 0 | 205 / 0 |
| Runtime | 1658 | 0 | 1658 / 0 |

plang tests: 568 total, 542 pass, 0 fail, 25 stale (they need the actions), 1 skipped.

The C# reds by name, compared with `../baseline-failures.txt`: none new. 145 stubs that need an action, and
`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, older than the branch.

The gate before it, on the commit before, had one more: this run's own weight test, flaky. It was rewritten (see the
summary). After this gate the db classes and `TableTypeTests` ran three times more, side by side: green each time but for
the stubs.
