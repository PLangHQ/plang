# v44: what was changed

| The path at build | Is |
|---|---|
| a table, column or data source that isn't there | refused, by what it is asked of (`IRefusing`) |
| a name that is no moment, or a moment the item takes no event on | refused |
| a hop with a variable in it (`[%name%]`) | `EventUnreached`, a warning, and the walk ends there |
| anything else that reaches nothing, whatever the error | `EventUnreached`, a warning, as on runtime2 |

- **The code:** `on/event.cs` (`Build`), `on/IRefusing.cs`, and the interface on `db/table/list` and `db/table/column/list`.
- **A goal that isn't there at all** (`GoalNotFound`) is a warning again too. The branch had made it refused.
- **What is before the variable** is looked at all the same: `%!db.table["itmes"].column[%name%]...` is refused for the table.
- **When it runs** nothing is changed: `Start` refuses what it did.

Tests in `EventTests`: `APathWithAVariableInIt_Builds_WithAWarning` (seven paths) and `AnEventOnAGoalWithAnOutdatedPr_Builds_WithAWarning` were red before the
fix. `APathWithAVariableAfterATableThatIsNotThere_IsRefusedAtBuild` and `AnEventOnATableAVariableNames_IsOnThatTable` hold what was right already. So does
`ASavedTable_WhoseDataSourceIsNoName_IsRefused`, for the reviewer's note that nothing tested it.
