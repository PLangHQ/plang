# tester v8: run 2 of stage 1 — PASS

Judged e1778a620 (production: 42b6bb0f9, unchanged since v7). Machine: planghost, i5-11300H, 8 cpus.

## Run here, on the real code

`SqlConnectionTests` 23, `SqlGateTests` 3, `SqlStatementTests` 53, `SqlRowsTests` 21, `TableTypeTests` 38: all green.
`SqlAllowListTests` 88, 24 red: the stubs that need an action, all in the baseline. No new red name.

## v7's findings: all closed

Each break put in again, each red now:

| | Break | Red |
|---|---|---|
| 1 | each row with positions of its own | `TenThousandRows…` select and csv |
| 2 | a file opened with leave to make it | `ADatabaseThatIsntThere_…` |
| 3 | stopped by `sqlite3_interrupt` | `AStatementThatIsStopped_LeavesTheHalfReadOneBesideItWhole` |
| 4 | `begin`/`rollback` count as reading | `ARollback_TheRowsAreAsTheyWere` |
| 5 | no writer's turn | `AWriter_WaitsForItsTurn` |
| 6 | csv: no `row.Clear()`; a lone `\r` is a record | `TheRowsOfACsv_AreItsRecords`, a case each |
| 7 | nothing is ever stopped | 4 named tests, the run ends by itself in 22 s |
| 8 | the folder's mode set though it was there | `AFolderThatIsThere_IsLeftAsItIs` |
| 9 | BLOB says `item`; long SQL kept; a gone pool keeps the connection; no `-wal` asked about | one test each, and `SqlGateTests` for `-wal` |

## Broken for the first time, all red

| Point | Break | Red |
|---|---|---|
| 2 | no WAL | `ADatabaseThatIsMade_IsInWal_InAFolderThatIsItsOwners` |
| 2 | a new folder not made its owner's alone (run alone) | the same |
| 4 | a yes read as no; a day or a time of day left as text | `AValue_ComesBackAsItsColumnIsDeclared`, their cases |
| 4 | a fraction of a second read wrong | the same, `timestamp` |
| 4 | an empty text, or empty bytes, bound as empty | the same, `Bytes_ComeBackAsBytes(0)` |
| 4 | a missing value passed over | `AValueFromTheRunBefore_IsNeverThere` |
| 4 | NaN taken | `ANumberADatabaseCantHold_IsRefused` |
| 5 | columns not read again after a new prepare | `AColumnThatIsAdded_IsInAKeptSelect` |
| 5 | the newest evicted, not the oldest | `MoreThanAConnectionKeeps_…` |
| 6 | an error on a later row dropped | `AnErrorOnTheWay_IsThrownToWhoeverAsksForThoseRows`, both |

Points 1, 7, 9 and the rest of 6 were broken in v7 and went red; production is the same and those tests are too, except
`RowsNobodyHasAnyMore` (broken by codeanalyzer v8, red) and `ARowThatIsAskedFor` (read, not broken: it asserts the
count of rows read after `IsEmpty`, so a count would be red).

One break stayed green and isn't a gap: without `view.Secret` in `statement/this.cs` `Bind`, a secret still goes as its
characters, since `View.Text` asks the same.

## Not done

- Coverage wasn't run; each point was broken instead.
- The full C# and plang runs weren't repeated (the coder's gate on 93e6935e5).
- The bench wasn't run; codeanalyzer's part.

## Process

The report.json session was written at the end, not at the start.
