# The gate, v34

`heavy ./dev.sh full` on e789758fd (planghost), analyzers on, no build error. Only `.bot/` changed after it. It ends in an error for the
reds and the stale tests below. No red is new against v33 (9eab2335b).

| Suite | Total | Red | Which |
|---|---|---|---|
| Modules | 8,151 | 3 | the 2 stubs in `SelectReadingTests` (stage 3), and the one below |
| Types | 1,223 | 0 | |
| Wire | 705 | 0 | the surface golden among them: it did not move, and is not re-pinned |
| Data | 1,024 | 0 | |
| Generator | 205 | 0 | |
| Runtime | 1,638 | 0 | |
| plang | 587 | 0 | 573 pass, 1 skipped, 13 stale: the 8 from before and this run's 5 (no .pr, the builder's) |

- The stubs: `TheSameTransactionDeletesAll_EveryRowIsStillThere`, `TheSameTransactionUpdatesAll_TheRowsAreAsTheyWere`.
- `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: red before too.

A first gate, on 3d390114f, had three more. All three are green in the one above.

- `EveryNavigableMethod_IsAFactReadForIt`: mine. `IsCached` is a method plang calls by a read, and each of those is named there with why
  that is all right. It is named now.
- `TheFileGoes_WhileOthersWrite_NoneThatCameAfterIsLost`: the test deletes a folder others write in, and one made a file in it meanwhile. It
  tries again now: 20 of 20 green, 4 at once.
- `TheNonce_IsRememberedForTheWindow` (signing): said `NonceReplay` where `Expired` was to come, once. Nothing this run changed is in
  signing, it was 6 of 6 green after, and I did not find why. It has a window of 1 ms.
