# tester v5, db-stage1 run 1, on 9ce445f80: PASS

Production code is unchanged since 28c9a0c59; rounds 4 and 5 added tests only. The new bodies check what their comments say.

## Mutations (mine, all reverted, rebuilt after)
| broken | red |
|---|---|
| attach limit 10, foreign keys off | `TheConnectionsSettings` |
| `create` no views, `query` no `index_xinfo`, `select` no recursion | the success rows and the list sweep |
| a list joining a table unchecked | `AListWithARowThatIsntOne` (3) |
| `!column` alone: value, walk, write | `ColumnAlone`, the two `!column.` rows |
| a column of a table with no rows | `AColumnOfATableWithNoRows` |
| `!count` ignores the read's error | `TheCountOfACsvFileThatIsGone` |

## Minor, for run 2 (not blocking)
1. No test names `SqlInvalid`, `ValueRefused`, `DatabaseBusy` or `SqlEmpty`.
2. A pragma added to `query`'s list turns nothing red (codeanalyzer v5's finding).

## Not run
The full C# sweep and `plang --test` (coder's gate on f48bd6aa9, same code); coverage.
