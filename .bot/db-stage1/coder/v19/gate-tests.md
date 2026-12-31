# The gate, run 6, round 2

`heavy ./dev.sh full` on b4a392e26 (planghost), analyzers on, no build error. Only `.bot/` changed after it. It ends with
exit 1, for the reds and the stale tests below.

| Suite | Total | Red | Which |
|---|---|---|---|
| Modules | 7,838 | 72 | 70 stubs for later runs (`Not implemented`), and the two below |
| Types | 1,223 | 0 | |
| Wire | 701 | 0 | |
| Data | 1,024 | 0 | |
| Generator | 205 | 0 | |
| Runtime | 1,638 | 0 | |
| plang | 582 | 0 | 573 pass, 1 skipped, 8 stale (no .pr) |

- `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: red before the run too.
- `NoBuiltGoalIsRefused`: names five `.pr` files, all in the untracked `scratchdb/` in this container.

Once in the sweep before the commit `S59_MakingRows_CostsNoExtraObjectPerField` was red: 3,507 bytes against a limit of 3,507,
usually 3,483. Alone it was green four times of four, and in the gate. This diff doesn't touch what it measures.
