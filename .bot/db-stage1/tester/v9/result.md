# v9: run 3, `row`. PASS, two minor gaps

Judged 23baf8041. Patterns followed: a type per kind (`row`), the value answers (`Rows`), the first asker makes it.

## Run (planghost)
`heavy ./dev.sh full`. C#: 12,330 tests, 146 red, all in Modules; no red name outside `baseline-failures.txt` (three
baseline names are green now). plang: 576, 550 pass, 0 fail, 25 stale, 1 skipped. The two decider pins the coder left
red are green; the pin's diff is 25 added lines. (I ran the full sweep again although CLAUDE.md says one per commit.)

## Breaks, one at a time, each reverted
| Break | Red |
|---|---|
| a row answers dict's own `count` | ReadingAColumnThatIsntThere |
| copy is a dict / clone is a dict | ItsCopyAndItsClone (each) |
| a new column changes the columns in place (shows in `%y%`) | SettingAColumn, ANewColumn_InATableStillBeingRead |
| values shift under a new column | 8 RowTests, 1 SqlRowsTests |
| an array handed to a plain list | ItsRowsInAPlainList |
| where/sort/unique/group lose the columns (`Some`) | RowTests, SqlRowsTests, TableStepTests |
| `Of(rows)` not the table's | SomeOfItsRows_OrAnotherOrder |
| `!` answers as a dict's | ADotIsAColumn_AndBangIsTheRowsOwn |
| a row's `Set` is the dict's | SettingAColumn |
| a value's properties dropped | AValueWithAPropertyOfItsOwn |
| column names case-sensitive | ARowWithNewNames, ADotIsAColumn |
| a row put in brings no columns | 14 RowTests, 1 SqlRowsTests |
| SQLite's first row read ahead taken wrongly | 3 SqlRowsTests |
| **csv places a field by its number, not its column** | **none** |

Row goals, with count, row `Set` and put-in broken together: NoCountIsAnError, ACountIsAColumn, AddWithNewColumns and
SetInATablesRow go red. SetInARow stays green with the dict's `Set` (the difference shows only in the columns an error
names and in a later copy; RowTests holds it). All eight `.pr` map their step text.

## Findings (minor, neither blocks)
1. `table/serializer/csv.cs` `place[]`: a csv with two headers of one name is new code with no test. With `row[c]` in its
   place RowTests, SqlRowsTests and TableStepTests stay green, and `a,A,b` would put the second `a` under `b` and lose
   `b`. Add: read `a,A,b` / `1,2,3`, expect `a` = 2, `b` = 3.
2. `RowTests.AForeach_AWhereAndASort_ReadANewColumn` runs no foreach, and no test runs `loop.foreach` over a table (the
   brief lists it). I probed `EnumerateItems`, which foreach calls: it gives rows.

## Not done
Coverage (each point was broken instead). The bench (codeanalyzer's). `Again` removed: codeanalyzer's break, not repeated.
