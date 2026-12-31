# The gate, v35

`heavy ./dev.sh full` on b95ff7bc4 (planghost), analyzers on, no build error. Only `.bot/` changed after it. It ends in an error for the three
reds below, which are all in v34's gate too.

| Suite | Total | Red | Which |
|---|---|---|---|
| Modules | 8,155 | 3 | the 2 stubs in `SelectReadingTests` (stage 3), and the one below |
| Types | 1,223 | 0 | |
| Wire | 706 | 0 | the surface golden among them: it did not move |
| Data | 1,024 | 0 | |
| Generator | 205 | 0 | |
| Runtime | 1,638 | 0 | |
| plang | 587 | 0 | 586 pass, 1 skipped (`DurationPartsAndCompare`), 0 stale; `setup/AStepAddedBetween` is green |

- The stubs: `TheSameTransactionDeletesAll_EveryRowIsStillThere`, `TheSameTransactionUpdatesAll_TheRowsAreAsTheyWere`.
- `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: red before too.
