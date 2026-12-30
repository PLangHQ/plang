# v13: run 4 after tester v13 — PASS

Judged `0e30ef3cb28289d735ad054955d044ebb3df7882`, on planghost. Next: tester.

## Scope

Since v12 (`64c821a62`) only two test files changed: four tests (44afba8dc). No production code, teaching, goal or
`.pr`. Builder v8 says nothing was rebuilt, which the diff bears out.

## The four tests

Each was run clean and then against the break it guards. Reverted, rebuilt, tree clean.

| Test | Break | Result |
|---|---|---|
| `AStepWithTwoInserts_AddsBoth_Once` | `Ends => action != null` | red |
| `AnInsertInALoop_AddsEachRow_Once` | `Ends` without its loop clause | red |
| `AnInsertInALoop_AddsEachRow_Once` | `Ends => action != null` | red |
| `ABuild_RunsNoSetup` | Setup started before the build check | red |
| `AConnectionThatGoesBack_UndoesItsOpenTransaction` | `Release` without `Undo()` | red |

Clean: `SetupRunTests` 46, 5 red, all `Not implemented` stubs for later runs; `SqlRowsTests` 24, 0 red.
The full sweeps weren't run again: the coder's gate (`coder/v14/gate-tests.md`) is on the same code.

The tests are at the level of the behaviour (a program on disk, a real pool), and each asks the file past plang or
takes the same handle again, so none asserts its own mechanism.

## Passes

No production lines changed, so OBP, shape smells, simplification and root cause have nothing new to judge. No new
member on the locked core. No bench: nothing it measures changed.

## Nit, not blocking

`PLang.Tests/Modules/App/Modules/db/SetupRunTests.cs:393`: the last `[Arguments]` and `public async Task
ATableWithoutItsId_IsNotMade` are on one line. The coder's, whenever the file is next open.

## Still open from earlier, not from this round

- Root app bytes outside the band since run 3 (v10 to v12): blocks the merge until a decision explains them. No
  architect commit since v12.
- Rows read ahead have no byte limit (security v7, low).
- `ContainsInWords` asks for lowercase words only, so it wouldn't see a lost `lower(@part)` (tester v13's note).
