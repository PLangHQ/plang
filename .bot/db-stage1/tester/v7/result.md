# tester v7: run 2 of stage 1 — FAIL (tests only)

Judged 1ee9c210e (code: 42b6bb0f9). No production fault found. Two tests pass whatever the code does, and four
behaviours have no test.

The coder's full run wasn't repeated. Run here: the four Sql classes on the real code (green, except the stubs that
need an action, all in the baseline). One full C# sweep ran on a mutant (findings 6, 8, 9): the gate's 146 reds, no new
name. Coverage wasn't run. Machine: this tester container, 8 cores.

## Findings

| | Severity | What | Break that stayed green |
|---|---|---|---|
| 1 | critical, false green | `TenThousandRowsOfFiveColumns_ShareTheirNames` (19f) measures **0 B a row**, select and csv, on the real code, so `< 710` always passes | every row builds its own positions (888 / 951 B) |
| 2 | major, false green | `ADatabaseThatIsntThere_IsAnError_AndIsntMade`: the app's folder doesn't exist, so SQLite couldn't make the file anyway | `Open()` with `SQLITE_OPEN_CREATE` |
| 3 | major | point 8: nothing holds the choice of the progress handler. `AChangeThatIsStopped`'s comment says a half-read answer beside it goes on; the test has none | stop by `sqlite3_interrupt`: a half-read select ends with `Cancelled` |
| 4 | major | point 6: `begin`/`rollback` as something that reads | `IsReading` without `Column.Count > 0`: a table selected in a transaction has 1 row of 1000 after `rollback`, no error |
| 5 | major | point 9: the one-writer turn | `_turn` removed: green, except `ManyThatWriteAtOnce_AllDo(file)` red once in 3 runs, after 5 s |
| 6 | major | csv now parsed straight into rows: a short record, and a lone `\r` at the end | no `row.Clear()`: the short record shows the row before's cell. No `TrimStart('\r')`: one row too many. Green in all of C# and the csv plang tests |
| 7 | minor | a broken stop hangs the run instead of naming a test (`AStatementThatRunsOn`, `AChangeThatIsStopped` have no `[Timeout]`; `IsEmpty` asking `Count` reports a timeout, but the process stays) | `_progress` answering 0 |
| 8 | minor | "a folder that is there is left as it is" | `Mode(0700)` on an existing folder too (it could be the app's own) |
| 9 | minor | not asserted: `binary` for a BLOB column; SQL over 10,000 chars not kept; a disposed pool closes what comes back; a refused `-wal` (`PermissionDenied`) | the first three removed |

## Fixes

1. Keep every table made while weighing, and give the bound a floor. `MoreProbes.cs.txt`.
2. Create the app's folder first. `MoreProbes.cs.txt`.
3–5. `ProbeTests.cs.txt`: three tests, each red with its break and green without.
6. Two cases, in `MoreProbes.cs.txt`.

## Broken, and a test went red

| Point | Break | Red |
|---|---|---|
| 1 one holder | `Release` doesn't check the holder | `AConnectionDisposedTwice_HasOneHolder`, `ManyThatTakeAndGiveBack` |
| 2 file | no `Look` before the open | `AFileThatBecameALink_IsNotOpened` (all four) |
| 5 kept | no `clear_bindings` | `AValueFromTheRunBefore_IsNeverThere` |
| 5 kept | kept by SQL alone | `TheSameSqlUnderAnotherList_…` |
| 5 kept | no `reset` | `OneStepRunAThousandTimes`, `AText_IsWhole` |
| 5 kept | a taken statement handed out again | `TheSameSqlWhileItsFirstAnswerIsHalfRead` |
| 5 memory | row not cleared; text laid out at its most | `AKeptStatement_HoldsNoRowItGave`, `ALongText_IsLaidOutAtItsLength` |
| 6 rows | `IsEmpty` asks `Count` | `ARowThatIsAskedFor` (timeout) |
| 6 rows | no lock on the reading | `ManyWhoAskAtOnce` |
| 6 rows | nothing read before a change | `TheSameConnectionChanges` |
| 6 rows | nothing read before it goes back | `TheConnectionGoesBack`, `RowsNobodyHasAnyMore` |
| 7 birth | table not born through `Create` | `ATablesBirth_RunsOnceForEachSelect` |
| 9 waiting | `Thread.Sleep` | `ThoseWhoWaitToWrite_HoldNoThread` |
| 9 busy | prepare doesn't retry | `ManyThatWriteAtOnce_AllDo(memory)`, 3 of 3 |
| run 1's gap | `user_version` added to `query`'s pragmas | `Query_ReadsThePragmas…` |

`SqlInvalid`, `ValueRefused`, `DatabaseBusy` and `SqlEmpty` are asserted now.

Dropped: `Open.Known` answering the count so far changes nothing, since no writer reads `BeginArray`'s count.
