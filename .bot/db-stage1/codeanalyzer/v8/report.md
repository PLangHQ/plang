# db-stage1 run 2, codeanalyzer v8: the tests added after tester v7

Judged `55f75d782`. **PASS, next: tester.**

## Scope

`75ab9b1e3..55f75d782` changes tests and `Tools/Bench/record.md` (my own v7 rows). Production is what v7 passed, so
the five passes on it stand, and this round is the deletion test on the new tests.

## Run

`SqlConnectionTests` 23, `SqlRowsTests` 21, `SqlGateTests` 3, `SqlStatementTests` 53, `TableTypeTests` 38: all green
(planghost). The coder's full run wasn't repeated.

## Broken, and seen red (all reverted)

| Break | Red |
|---|---|
| each row with a positions dictionary of its own | `TenThousandRowsOfFiveColumns_ShareTheirNames`, select 1,490 B and csv 1,527 B against 820 |
| `Open()` may make the file | `ADatabaseThatIsntThere_…` |
| the folder's mode set though it was there | `AFolderThatIsThere_IsLeftAsItIs` |
| no `-wal` among the files asked about | `AFileBesideIt_…(-wal)`, `AFileThatBecameALink_IsNotOpened(-wal)` |
| a pool that is gone keeps the connection | `AConnectionThatComesBackToAPoolThatIsGone_IsClosed` |
| no writer's turn | `AWriter_WaitsForItsTurn` |
| stop by `sqlite3_interrupt` | `AStatementThatIsStopped_LeavesTheHalfReadOneBesideItWhole` |
| nothing is ever stopped | that one, `AStatementThatRunsOn_…` (both), `AChangeThatIsStopped_…`; red in seconds, no hang |
| `begin`/`rollback` count as reading | `ARollback_TheRowsAreAsTheyWere` |
| a statement holds its answer strongly | `RowsNobodyHasAnyMore_AreNotRead`, at its 10 s limit |
| long SQL is kept | `SqlThatIsLong_IsntKept(11000)` |
| csv: no `row.Clear()`; half a line break is a record | `TheRowsOfACsv_AreItsRecords`, a case each |

Not broken here: the `binary` column assert, and `ARowThatIsAskedFor` without its timeout (read: it asserts the exact
count of rows read, against 100,000).

## One nit, not blocking

`SqlConnectionTests.cs:176-177`: `Seconds = 50_000_000` is a count of numbers, not seconds, and `Long(count)` is named
for what its statement does to the clock. Creative name. `Numbers(count)` and `TooMany` would say what they are. For
the coder's next change there.

## Bench

Not run: the diff touches nothing `run.sh` measures. v7's rows (`db`, birth, request) are for this production code.

## For the architect, unchanged

- v6's two: a `decimal` past 15 digits isn't exact; a later step's `timeout` during reading ends the table.
- Security v5's three low ones and the linked companions, for run 3.
