# The gate, v37

`heavy ./dev.sh full` on 4c7b3531e, analyzers on, no build error. Only `.bot/` changed after it. It ends in an error for the one red below.

| Suite | Total | Red | Which |
|---|---|---|---|
| Modules | 9,016 | 1 | `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, the known one |
| Types | 1,446 | 0 | |
| Wire | 726 | 0 | |
| Data | 1,012 | 0 | |
| Generator | 207 | 0 | |
| Runtime | 1,669 | 0 | |
| plang | 647 | 0 | 645 pass, 1 skipped, 1 stale: `setup/AnIndexIsUsed`, which the builder builds |

The gate before it, on b0b0e4f66, had one red more: `ALateSuccess_IsCached_WhenTheDeadlineIsOutermost`. The summary says why, and 4c7b3531e mends it.
