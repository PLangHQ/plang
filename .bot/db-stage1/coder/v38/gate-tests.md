# The gate, v38

`heavy ./dev.sh full` on ad015e068, analyzers on, no build error. Only `.bot/` changed after it. It ends in an error for the one red below.

| Suite | Total | Red | Which |
|---|---|---|---|
| Modules | 9,032 | 1 | `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, the known one |
| Types | 1,446 | 0 | |
| Wire | 726 | 0 | |
| Data | 1,012 | 0 | |
| Generator | 207 | 0 | |
| Runtime | 1,669 | 0 | |
| plang | 647 | 0 | 646 pass, 1 skipped, 0 stale |
