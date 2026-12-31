# The gate, run 8

`heavy ./dev.sh full` on 4636c62b4 (planghost), analyzers on, no build error. Only `.bot/` changed after it. It ends with exit 1, for
the reds and the stale tests below. No red is new against run 7's end (aaa1df022).

| Suite | Total | Red | Which |
|---|---|---|---|
| Modules | 8,022 | 21 | 20 stubs for later runs (`Not implemented`), and the one below |
| Types | 1,223 | 0 | |
| Wire | 704 | 0 | the decider's pins and the surface golden among them |
| Data | 1,024 | 0 | |
| Generator | 205 | 0 | |
| Runtime | 1,638 | 0 | |
| plang | 582 | 0 | 573 pass, 1 skipped, 8 stale (no .pr, run 9) |

- The stubs: 18 in `BuildCheckTests` (run 9), 2 in `SelectReadingTests` (stage 3).
- `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: red before the run too.
