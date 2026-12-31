# The gate, run 4, second round

`heavy ./dev.sh full` on 444f24551 (planghost), analyzers on, no build error. Only `.bot/` changed after it.

| Suite | Total | Red | Which |
|---|---|---|---|
| Modules | 7,583 | 108 | the same 108 as in the first round: 107 stubs for later runs (`Not implemented`), and `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` |
| Types | 1,223 | 0 | |
| Wire | 701 | 0 | |
| Data | 1,023 | 0 | |
| Generator | 205 | 0 | |
| Runtime | 1,641 | 0 | three more than before: `SqlTheStepSaysInOtherWords_IsTaken` |
| plang | 578 | 0 | 550 pass, 1 skipped, 27 stale (no .pr), as before; the builder builds nine of them |

No name is red that wasn't before.

Mutations, each reverted:

- the run's open rows not read before a step: `ASecondSelect_SeesWhatWasWrittenSinceTheFirst` and `ACalledGoalsSelect_SeesWhatWasWritten` turned red;
- `[Implied]` taken off `insert`'s `Sql`: its case of `SqlTheStepSaysInOtherWords_IsTaken` turned red.
