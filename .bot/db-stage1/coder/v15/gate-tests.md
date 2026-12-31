# The gate, run 5

`heavy ./dev.sh full` on 4d6fc8c89 (planghost), analyzers on, no build error. Only `.bot/` changed after it.

| Suite | Total | Red | Which |
|---|---|---|---|
| Modules | 7,755 | 92 | 91 stubs for later runs (`Not implemented`), and `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red before the branch's run 5 too |
| Types | 1,223 | 0 | |
| Wire | 701 | 0 | |
| Data | 1,023 | 0 | |
| Generator | 205 | 0 | |
| Runtime | 1,641 | 0 | |
| plang | 582 | 0 | 559 pass, 1 skipped, 22 stale (no .pr): the 18 from before and the four new ones, the builder's to build |

It was 108 red after run 4. 17 of those stubs are green now. One name is new, `SqlThatReachesPastTheDatabase_IsRefusedByTheBuild`:
the build's own check in test 19, which run 6 makes, as a test of its own.

What was broken on purpose, and what went red (all put back):

| Break | Red |
|---|---|
| a list with no transaction | `TheThirdOfFiveFails_NoneIsSaved` (all three), `AnUpdateWhereOneRowChangesNothing…`, `ARowWithNoFields…` |
| foreign keys on in a drop | `ADrop_TakesNoOtherTablesRows…`, `ATable_IsMadeAgain_WithAForeignKey` |
| foreign keys not put on again | `ADropThatIsStopped_LeavesForeignKeysOn`, `AConnectionGivenBackUnkeyed…` and ten more |
| the marks not compared | `ATableRenamedToTheMarks_IsUndone` |
| a warning's failure not answered | `AWarningThatCantBeWritten_IsTheStepsError` (all three) |
| one read list counts for all | `OfTwoLists_TheOneThatIsntRead_StopsTheStep` (all three) |
| `snowflake()` for anyone | `Snowflake_InAViewOrATrigger_IsRefused` |
| an upsert answers the new id | `AnUpsert_AnswersTheIdTheRowHas` |
| the database made before the list is read | `AListThatCantBeRead_Stops_AndNothingIsBegun` |
