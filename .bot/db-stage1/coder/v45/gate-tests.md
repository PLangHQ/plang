# The gate, v45

`heavy ./dev.sh full` on 395e050aef, analyzers on, no build error. Only `.bot/` changed after it.

| Suite | Total | Red |
|---|---|---|
| Modules | 9,115 | 1 |
| Types | 1,446 | 0 |
| Wire | 726 | 0 |
| Data | 1,012 | 0 |
| Generator | 207 | 0 |
| Runtime | 1,669 | 0 |
| plang | 661 | 0: 660 pass, 1 skipped, none stale |

Red in Modules: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, the known one.

Modules had 9,106 in v44: 9 cases are new, all in `EventTests`.
