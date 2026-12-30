# The gate, v31

`heavy ./dev.sh full` on c864e310e (planghost), analyzers on, no build error. Only `.bot/` changed after it. It ends with exit 1, for
the reds and the stale tests below. No red is new against v30 (329460e34), and its 18 stubs in `BuildCheckTests` are green.

| Suite | Total | Red | Which |
|---|---|---|---|
| Modules | 8,125 | 3 | the 2 stubs in `SelectReadingTests` (stage 3), and the one below |
| Types | 1,223 | 0 | |
| Wire | 704 | 0 | the surface golden among them, not re-pinned |
| Data | 1,024 | 0 | |
| Generator | 205 | 0 | |
| Runtime | 1,638 | 0 | |
| plang | 582 | 0 | 573 pass, 1 skipped, 8 stale (no .pr, run 10) |

- The stubs: `TheSameTransactionDeletesAll_EveryRowIsStillThere`, `TheSameTransactionUpdatesAll_TheRowsAreAsTheyWere`.
- `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: red before too.
