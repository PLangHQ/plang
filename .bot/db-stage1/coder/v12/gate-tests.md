# The gate, run 4 after the review

`heavy ./dev.sh full` on e3a846805 (planghost), analyzers on, no build error. Only `.bot/` changed after it.

| Suite | Total | Red | Which |
|---|---|---|---|
| Modules | 7,593 | 108 | the same 108 as before: 107 stubs for later runs (`Not implemented`), and `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` |
| Types | 1,223 | 0 | |
| Wire | 701 | 0 | |
| Data | 1,023 | 0 | |
| Generator | 205 | 0 | |
| Runtime | 1,641 | 0 | |
| plang | 578 | 0 | 559 pass, 1 skipped, 18 stale (no .pr) |

No name is red that wasn't before. The ten new cases in Modules: `Setup_Runs_WhateverItsCase` (5),
`TwoSetupsThatDifferInCaseAlone_StopTheStart`, `AnInsertThatAddsNoRow_AnswersEmpty` (3) and
`AnInsertThatAddsNoRow_InSetup_AnswersEmpty_AndIsMarked`. Eight were red before the fix. The other two are
`/setup.goal`, with its .goal file and without it, which ran before too.
