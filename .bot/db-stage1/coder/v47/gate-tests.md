# The gate, v47

`heavy ./dev.sh full` on 3e178c14cc, analyzers on, no build error. Only `.bot/` changed after it. `origin/runtime2` has no commit that isn't in it.

| Suite | Total | Red |
|---|---|---|
| Modules | 9,129 | 1 |
| Types | 1,446 | 0 |
| Wire | 726 | 0 |
| Data | 1,012 | 0 |
| Generator | 207 | 0 |
| Runtime | 1,674 | 0 |
| plang | 661 | 0: 660 pass, 1 skipped, none stale |

Red in Modules: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, the known one.

Modules had 9,115 in v46: 14 cases are new, all in `EventTests`. The surface golden is unchanged.
