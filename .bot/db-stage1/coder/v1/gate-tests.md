# The gate on b566e0ab5

`heavy ./dev.sh full`: analyzers on, builds clean.

| suite | total | failed | at the baseline |
|---|---|---|---|
| Modules | 7306 | 146 | 7288 / 149 |
| Types | 1221 | 0 | 1221 / 0 |
| Wire | 701 | 0 | 701 / 0 |
| Data | 1006 | 0 | 1006 / 22 |
| Generator | 205 | 0 | 205 / 0 |
| Runtime | 1658 | 0 | 1658 / 0 |

plang tests: 568 total, 541 pass, 0 fail, 26 stale, 1 skipped (the same as at the baseline).

## Red before this branch's work, and still

- `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`

## Runs 2 and 3: 145 stubs, each "Not implemented"

- `ABuild_OfAnAppWhoseDataSourceHasAPath_MakesNoFile`
- `ACancelInTheMiddle_ClosesTheReading`
- `AChangedCreateDataSource_TakesTheOldRowsPlace`
- `AChangedSetupStep_Runs_AndTheBuildWarned`
- `AColumnNoTableHas_StopsTheBuild_AndNamesTheColumns`
- `AColumnTheTableLacks_InAWholeList_StopsTheBuild`
- `ADataSourceName_IsLowerCase`
- `ADatabaseThatCantNameColumns_TheBuildSaysSo`
- `ADatabaseThatCantSayWhatAStatementDoes_TheStepIsRefused`
- `ADeletedMainDatabase_GetsItsTablesAgain_ButNoOtherStepRunsAgain`
- `ADeviceName_IsWrittenInTheCodeForm` (3)
- `AFailingSetupStep_IsLoud_AndTheNextStartGoesOnFromIt`
- `AFailingStepInAUsersSetupGoal_SavesNothing_AndIsTriedAgain`
- `AFileWithACapital_Stops_SaysToRenameIt_AndNothingIsMade`
- `AForeignKeyToNothing_IsPlangsOwnError_WithNoRowValue`
- `AGivenPath_IsMadeLowerCase`
- `AGoalCalledOnAnotherActor_HasItsCallers`
- `AGoalNamedSetup_SentToTheApp_NeverRuns`
- `AGoalThatSetsNone_WithATableTwoDataSourcesHave_Warns_AndNamesBoth`
- `AKindThatIsAPath_StopsTheStep_AndLoadsNothing`
- `AListLongerThanTheDatabaseTakes_StopsInPlangsWords`
- `ALiteralNameBesideTheOneWithAVariable_StopsTheBuild`
- `ALongerId_Stops` (2)
- `AMissingRequiredValue_IsPlangsOwnError_WithNoRowValue`
- `ANameWrittenOut_GivesTheSetupGoalItsValue`
- `ANumberAndTheSameAsText_AreOneFolder`
- `AParallelCall_KeepsWhatItWasCalledWith`
- `APathIntoAUsersFolder_IsRefused`
- `APathThroughALink_IsRefused`
- `APathThroughDotDot_IsRefused`
- `APathToTheSystemStore_IsRefused`
- `APoolHeldByOthers_StopsWithAnError`
- `ARowWithoutARequiredField_SavesNoRow`
- `ASavedStep_WhoseColumnIsDropped_IsBuiltAgain`
- `ASavedStep_WhoseTableIsNowInTwo_Warns`
- `ASecretByItself_IsSavedWhole`
- `ASecretInsideADict_Stops_AndNamesIt`
- `ASetupGoal_NamedByAVariable_StopsTheBuild`
- `ASetupGoal_ThatIsNotThere_StopsTheBuild`
- `ASetupThatIsNotBuiltYet_IsSaidAsSetup`
- `ASqliteDataSourceInTheSameApp_StillGoesToSqlite`
- `ASubApp_BeginsOnItsOwnData_AndTouchesNothingOfItsMakers`
- `ATableOnlyAnotherDataSourceHas_InAGoalThatSetsOne_StopsTheBuild_AndNamesThatDataSource`
- `ATableThatIsThereAndLacksAColumn_TheWarningNamesIt`
- `AUniqueValueTwice_IsPlangsOwnError_WithNoRowValue`
- `AUsersFolderSwappedForALinkInUse_IsRefused`
- `AUsersFolderThatIsALink_IsRefused`
- `AWholeList_WithNoColumnNamed_Stops`
- `AWholeList_WithNoColumnNamed_Warns`
- `AfterADotAndAnIf_StillOne`
- `AfterAnAskThatWaited_TheGoalIsOnTheSameUsers`
- `AfterCount_AllAreRead_AndASecondCountReadsNoMore`
- `AfterTheCalledGoalFails_AndTheCallerHandlesIt_TheCallerIsOnItsOwn`
- `AfterTheCalledGoalIsCancelled_TheCallerIsOnItsOwn`
- `AfterTheCalledGoalRunsOutOfTime_TheCallerIsOnItsOwn`
- `AfterTheStep_OneRowIsRead`
- `AfterTheThirdRow_Three`
- `AnAnswerTheActionCannotHold_IsRefused_AndTheNextQuestionSaysWhy` (4)
- `AnEndlessQuery_Cancelled_Stops_AndTheNextStepWorks`
- `AnEndlessQuery_UnderATimeLimit_Stops_AndTheNextStepWorks`
- `AnEventsDrop_WhileADatabaseIsSetUp_IsRefused`
- `AnEventsGoal_SayingInDataSourceData_WritesInTheMainOne`
- `AnEventsGoal_WithNothingSaid_WritesInTheStepsDataSource`
- `AnEventsWriteDuringSetup_TakesPartAndNeverStartsItAgain`
- `AnIdOf64Characters_HasItsOwnFolder`
- `AnIdThatIsNoName_Stops_AndMakesNoFolder` (7)
- `AnotherConnectionUpdatesAll_TheRowsAreAsTheyWere`
- `AnyOtherCharacter_IsWrittenAsItsCode_InsideTheDataSourcesFolder` (5)
- `BeforeAnAskThatWaits_TheConnectionGoesBack_AndEveryRowIsThereAfter`
- `BothMainSetupFiles_StopTheBuild`
- `CalledUnderAUser_ReadsThatUsers`
- `CalledWithNothingSet_Stops_AndNamesTheDataSourceThatHasIt`
- `CallingASetupGoal_StopsAtItsFirstCreate`
- `CreateDataSource_OutsideSetup_StopsTheBuild`
- `EachRowOfAListAndOfAnInsertSelect_GetsItsOwnId`
- `IdsFromManyThreads_NeverRepeat`
- `IdsThatDifferInCapitals_AreTwoFolders`
- `InASetupGoalWithNoVariable_AStepThatIsNoDbStep_StopsTheBuild`
- `InASetupGoalWithNoVariable_AStepThatNamesData_StopsTheBuild`
- `InASetupGoalWithNoVariable_SetDataSource_StopsTheBuild`
- `InAUsersSetupGoal_APathOtherThanTheNames_StopsTheBuild`
- `InAUsersSetupGoal_AStepThatIsNoDbStep_StopsTheBuild`
- `InAUsersSetupGoal_AStepThatNamesData_StopsTheBuild`
- `InAUsersSetupGoal_SetDataSource_StopsTheBuild`
- `ManyWritersAtOnce_AreAllSaved_AndNoThreadStandsWaiting`
- `MoreOpenSelectsThanConnections_AreAllRead`
- `OneSetupGoalForTwoDataSources_WithAStepThatFitsOne_StopsTheBuild_AndNamesTheOther`
- `QueryAndExecute_MakeNothing` (4)
- `Reading_MakesNoFile_TheFirstWriteDoes`
- `SqlThatFailsWhenItRuns_FailsInItsOwnStep`
- `SqlThatReachesPastTheDatabase_IsRefused_AndNoFileIsMade` (8)
- `TheActions_AskOnlyTheDataSourcesOwnDatabase`
- `ThePr_OfADeleteThatTakesRowsAlong_DeletesFromBothTables`
- `ThePr_OfAJoin_NamesBothTables`
- `ThePr_OfAnInsert_NamesTheColumnsTheStepNames`
- `ThePr_OfAnUpdate_NamesTheColumnItUpdates`
- `ThePr_OfSelectNameWherePhone_ReadsNameAndPhone`
- `ThePr_OfSelectStar_SaysItReadsEveryColumn_AndNamesNone`
- `TheSameStep_SayingInDataSourceData_HasNoWarning`
- `TheSameTransactionDeletesAll_EveryRowIsStillThere`
- `TheSameTransactionUpdatesAll_TheRowsAreAsTheyWere`
- `TheSetupGoalsVariable_IsTheNamesValue_NeverTheSignedInUsers`
- `TheTableOfWhatSetupHasRun_IsRefused` (8)
- `TheVariableChangedAfterSet_StillTheFirstCustomers`
- `TwoFirstWritesAtOnce_MakeOneDatabase`
- `TwoNamesWithTheSameWrittenParts_StopTheBuild`
- `TwoReadsAtOnce_OfDatabasesThatArentThere_EachFindsItsOwn`
- `TwoStepsWithTheSameWords_AreTwoSteps`
- `UnreadRows_AtTheGoalsEnd_TheConnectionGoesBack`
- `UnreadRows_ReadByTheCaller_AreAllThere`
- `WhatIsThereAlready_WarnsForEach`
- `WhatTheLlmSaysIsTouched_IsNotTaken`

## plang tests with no .pr yet (26, stale)

`ACsvToo` is this run's, and the builder's to build. The rest belong to runs 2 and 3.

- `test/plan/db/app/type/table/ACsvToo.test.goal`
- `test/plan/db/app/type/table/ADotIsAColumn.test.goal`
- `test/plan/db/app/type/table/ListStepsTakeIt.test.goal`
- `test/plan/db/app/type/table/TheTablesOwn.test.goal`
- `test/plan/db/module/db/delete/RowsTaken.test.goal`
- `test/plan/db/module/db/insert/AStatementInAValue.test.goal`
- `test/plan/db/module/db/insert/ListAndForm.test.goal`
- `test/plan/db/module/db/insert/TheIdAndTheRowComeBack.test.goal`
- `test/plan/db/module/db/insert/TypesComeBack.test.goal`
- `test/plan/db/module/db/query/OtherSql.test.goal`
- `test/plan/db/module/db/select/ContainsInWords.test.goal`
- `test/plan/db/module/db/select/CountIsANumber.test.goal`
- `test/plan/db/module/db/select/InAList.test.goal`
- `test/plan/db/module/db/select/NoRowIsEmpty.test.goal`
- `test/plan/db/module/db/select/WordsBecomeSql.test.goal`
- `test/plan/db/module/db/setup/AStepAddedBetween.test.goal`
- `test/plan/db/module/db/setup/AlreadyThereGoesOn.test.goal`
- `test/plan/db/module/db/setup/NobodyHasWritten.test.goal`
- `test/plan/db/module/db/setup/RunsOnceInAnAppsLife.test.goal`
- `test/plan/db/module/db/source/ACalledGoalNamesData.test.goal`
- `test/plan/db/module/db/source/ASharedGoalUsesItsCallers.test.goal`
- `test/plan/db/module/db/source/CalledGoalsAreOnIt.test.goal`
- `test/plan/db/module/db/source/EachUserReadsItsOwn.test.goal`
- `test/plan/db/module/db/source/TheCallerIsBack.test.goal`
- `test/plan/db/module/db/update/RowsChanged.test.goal`
- `test/plan/db/module/db/upsert/SameIdBothTimes.test.goal`
