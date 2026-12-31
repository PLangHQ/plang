# The gate, v30

`heavy ./dev.sh full` on 329460e34 (planghost), analyzers on, no build error. Only `.bot/` changed after it. It ends with exit 1, for
the reds and the stale tests below. No red is new against v29 (4636c62b4).

| Suite | Total | Red | Which |
|---|---|---|---|
| Modules | 8,025 | 21 | 20 stubs for later runs (`Not implemented`), and the one below |
| Types | 1,223 | 0 | |
| Wire | 704 | 0 | the surface golden among them, not re-pinned |
| Data | 1,024 | 0 | |
| Generator | 205 | 0 | |
| Runtime | 1,638 | 0 | |
| plang | 582 | 0 | 573 pass, 1 skipped, 8 stale (no .pr, run 9) |

- The stubs: 18 in `BuildCheckTests` (run 9), 2 in `SelectReadingTests` (stage 3).
- `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: red before too.

Three tests are new. `OneInMemory_…` and `ASecretAsTheAnswer_…` were red before the fix; `AnAnswerThatIsNeither_IsAskedAgain` holds what was
so already. With the override in `db.setting` gone and the base as it was, `WhatIsNoCount_IsRefused_HoweverItIsSet` was red three times.
Two mutations were red: memory ones counted, and a setting that isn't there not made (`Debug_LlmView_AStepHoldingTheApp_IsShown`).
