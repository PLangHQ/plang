# webserver, stage 2, run 1, round 3

The code is `c8c116565`.

## The two findings

1. **A refused parameter is shown as the step wrote it**, `%x%`, never what the variable holds (`goal/call.cs`, `Unnamed`). It asks the parameter itself. The look-up in the action's rows is gone rather than kept with a fallback: a composed call has no rows, and one question is enough. Tests: `EventDataTests.AParameterWithNoName_IsRefused_AsItWasWritten`, red before the fix, and the direct call's test in `CallTests` now checks the text too. A route and `on start` go through the same line and have no test of their own.
2. **Only the list the scan fills has room for its classes from the start** (`type/list/Code.cs`, `this.cs`). An app's own layer starts empty.

## Bytes

Release, `DOTNET_TieredPGO=0`, planghost (i5-11300H, 8 cpus), the four run side by side, 500 requests. Not rows for `record.md`.

| KB | Parent (`a53873144`, the review's row) | Reviewed | Now |
|---|---|---|---|
| sub birth | 35 | 39 | **35** |
| root birth | 2,040 | 2,068 | **2,066** |
| sub request | 194 | 183 | **182** |
| root request | 3,126 | 3,162 | **3,175** (500 requests, the others 3,000; last round's code gave 3,173 at 500) |

## The gate

`heavy ./dev.sh full` on `c8c116565`. After it, only reports.

| Suite | Total | Red |
|---|---|---|
| Modules | 7391 | 70: run 2's 68 stubs (by name in `v3/result.md`), `AListOfAddresses_TakesOneFromAVariable`, `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` |
| Types, Wire, Data, Generator, Runtime | 1311, 714, 990, 207, 1681 | 0 |
| plang --test | 598 | 0 (581 pass, 1 skipped, 16 stale: run 2's) |

## For the architect

The review's four points (`codeanalyzer/v4/report.md`) are untouched: `on start … in parallel`, the two internal members, the ones open from v3, and the backlog one.
