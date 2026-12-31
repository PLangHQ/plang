# The gate, run 7 after v21's review

`heavy ./dev.sh full` on 28f5741fd (planghost), analyzers on, no build error. Only `.bot/` changed after it. It ends with
exit 1, for the reds and the stale tests below. No red is new against 10df24512; six tests are.

| Suite | Total | Red | Which |
|---|---|---|---|
| Modules | 7,918 | 22 | 20 stubs for later runs (`Not implemented`), and the two below |
| Types | 1,223 | 0 | |
| Wire | 704 | 0 | |
| Data | 1,024 | 0 | |
| Generator | 205 | 0 | |
| Runtime | 1,638 | 0 | |
| plang | 582 | 0 | 573 pass, 1 skipped, 8 stale (no .pr, run 8) |

- The stubs: 18 in `BuildCheckTests` (run 8), 2 in `SelectReadingTests` (stage 3).
- `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: red before the run too.
- `NoBuiltGoalIsRefused`: names five `.pr` files, all in the untracked `scratchdb/` in this container.
