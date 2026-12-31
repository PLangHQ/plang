# The gate, v36

`heavy ./dev.sh full` on 058e502de, analyzers on, no build error. Only `.bot/` changed after it. It ends in an error for the one red below.

| Suite | Total | Red | Which |
|---|---|---|---|
| Modules | 8,999 | 1 | `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` |
| Types | 1,446 | 0 | |
| Wire | 726 | 0 | both goldens among them |
| Data | 1,012 | 0 | |
| Generator | 207 | 0 | |
| Runtime | 1,669 | 0 | |
| plang | 646 | 0 | 645 pass, 1 skipped, 0 stale |

The one red is the one the brief names: the container runs as root, which reads any file. So nothing is red that isn't red on runtime2.
