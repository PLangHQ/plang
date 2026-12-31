# The gate, v42

`heavy ./dev.sh full` on ca88760d4, analyzers on, no build error. Only `.bot/` changed after it.

| Suite | Total | Red |
|---|---|---|
| Modules | 9,083 | 1 |
| Types | 1,446 | 0 |
| Wire | 726 | 0 |
| Data | 1,012 | 0 |
| Generator | 207 | 0 |
| Runtime | 1,669 | 0 |
| plang | 661 | 0: 646 pass, 1 skipped, 14 stale |

Red in Modules: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, the known one. The three that waited for 208 in v41 are green.

The 14 stale are all of `test/plan/db/module/on/event/`: they have no `.pr` until the builder builds them.

Modules had 9,068 in v41: 15 cases are new, all in `EventTests`.
