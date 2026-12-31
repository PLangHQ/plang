# The gate, run 4 after two renames

`heavy ./dev.sh full` on a3566b988 (planghost), analyzers on, no build error. Only `.bot/` changed after it.

| Suite | Total | Red | Which |
|---|---|---|---|
| Modules | 7,593 | 108 | the same 108 as before: 107 stubs for later runs (`Not implemented`), and `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` |
| Types | 1,223 | 0 | |
| Wire | 701 | 0 | |
| Data | 1,023 | 0 | |
| Generator | 205 | 0 | |
| Runtime | 1,641 | 0 | |
| plang | 578 | 0 | 559 pass, 1 skipped, 18 stale (no .pr) |

No name is red that wasn't before.
