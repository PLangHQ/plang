# The gate, run 4 after the tester

`heavy ./dev.sh full` on 44afba8dc (planghost), analyzers on, no build error. Only `.bot/` changed after it.

| Suite | Total | Red | Which |
|---|---|---|---|
| Modules | 7,597 | 108 | the same 108 as before: 107 stubs for later runs (`Not implemented`), and `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` |
| Types | 1,223 | 0 | |
| Wire | 701 | 0 | |
| Data | 1,023 | 0 | |
| Generator | 205 | 0 | |
| Runtime | 1,641 | 0 | |
| plang | 578 | 0 | 559 pass, 1 skipped, 18 stale (no .pr) |

No name is red that wasn't before. The four new ones, and the break that turns each red (all reverted):

| Test | Break |
|---|---|
| `SetupRunTests.AStepWithTwoInserts_AddsBoth_Once` | any action marks the step: only `a` is added |
| `SetupRunTests.AnInsertInALoop_AddsEachRow_Once` | the same, and also `Ends` without its loop clause alone |
| `SetupRunTests.ABuild_RunsNoSetup` | Setup started before the build check |
| `SqlRowsTests.AConnectionThatGoesBack_UndoesItsOpenTransaction` | `Release` without `Undo()` |
