namespace PLang.Tests.App.Modules.db;

/// <summary>
/// The build makes the app's data sources in memory and checks every step's SQL against them. The llm's answer is a
/// canned one (the decider's and the writer's handler), so what is tested is the check.
/// </summary>
public class BuildCheckTests
{
    [Test] public void AColumnNoTableHas_StopsTheBuild_AndNamesTheColumns()
        => Assert.Fail("Not implemented");

    [Test] public void ATableOnlyAnotherDataSourceHas_InAGoalThatSetsOne_StopsTheBuild_AndNamesThatDataSource()
        => Assert.Fail("Not implemented");

    // said as that, never as bad SQL
    [Test] public void ASetupThatIsNotBuiltYet_IsSaidAsSetup()
        => Assert.Fail("Not implemented");

    [Test] public void AGoalThatSetsNone_WithATableTwoDataSourcesHave_Warns_AndNamesBoth()
        => Assert.Fail("Not implemented");

    [Test] public void TheSameStep_SayingInDataSourceData_HasNoWarning()
        => Assert.Fail("Not implemented");

    // a table added in Setup is now in two data sources, and the goal that reads it isn't built again
    [Test] public void ASavedStep_WhoseTableIsNowInTwo_Warns()
        => Assert.Fail("Not implemented");

    // a column dropped in Setup that a saved step reads: the step is built again, and the build stops when nothing fits
    [Test] public void ASavedStep_WhoseColumnIsDropped_IsBuiltAgain()
        => Assert.Fail("Not implemented");

    // the build stops each time, and its error says what to do
    [Test] public void CreateDataSource_OutsideSetup_StopsTheBuild() => Assert.Fail("Not implemented");
    [Test] public void ASetupGoal_ThatIsNotThere_StopsTheBuild() => Assert.Fail("Not implemented");
    [Test] public void ASetupGoal_NamedByAVariable_StopsTheBuild() => Assert.Fail("Not implemented");
    [Test] public void BothMainSetupFiles_StopTheBuild() => Assert.Fail("Not implemented");
    [Test] public void TwoNamesWithTheSameWrittenParts_StopTheBuild() => Assert.Fail("Not implemented");
    [Test] public void ALiteralNameBesideTheOneWithAVariable_StopsTheBuild() => Assert.Fail("Not implemented");

    // a setup goal holds only db steps, all on its own database, reading only the whole paths in its name
    [Test] public void InAUsersSetupGoal_AStepThatIsNoDbStep_StopsTheBuild() => Assert.Fail("Not implemented");
    [Test] public void InAUsersSetupGoal_APathOtherThanTheNames_StopsTheBuild() => Assert.Fail("Not implemented");
    [Test] public void InAUsersSetupGoal_AStepThatNamesData_StopsTheBuild() => Assert.Fail("Not implemented");
    [Test] public void InAUsersSetupGoal_SetDataSource_StopsTheBuild() => Assert.Fail("Not implemented");

    // the same rules where the name has no variable
    [Test] public void InASetupGoalWithNoVariable_AStepThatIsNoDbStep_StopsTheBuild() => Assert.Fail("Not implemented");
    [Test] public void InASetupGoalWithNoVariable_AStepThatNamesData_StopsTheBuild() => Assert.Fail("Not implemented");
    [Test] public void InASetupGoalWithNoVariable_SetDataSource_StopsTheBuild() => Assert.Fail("Not implemented");

    [Test] public void OneSetupGoalForTwoDataSources_WithAStepThatFitsOne_StopsTheBuild_AndNamesTheOther()
        => Assert.Fail("Not implemented");

    // the path is given in create data source: a build makes no file there, or anywhere else
    [Test] public void ABuild_OfAnAppWhoseDataSourceHasAPath_MakesNoFile()
        => Assert.Fail("Not implemented");

    // The .pr says which tables and columns a step reads, updates, inserts into or deletes from, as the database
    // found them.
    [Test] public void ThePr_OfSelectStar_SaysItReadsEveryColumn_AndNamesNone() => Assert.Fail("Not implemented");
    [Test] public void ThePr_OfSelectNameWherePhone_ReadsNameAndPhone() => Assert.Fail("Not implemented");
    [Test] public void ThePr_OfAJoin_NamesBothTables() => Assert.Fail("Not implemented");
    [Test] public void ThePr_OfAnUpdate_NamesTheColumnItUpdates() => Assert.Fail("Not implemented");
    [Test] public void ThePr_OfAnInsert_NamesTheColumnsTheStepNames() => Assert.Fail("Not implemented");
    [Test] public void ThePr_OfADeleteThatTakesRowsAlong_DeletesFromBothTables() => Assert.Fail("Not implemented");

    // columns the llm's answer claims are not taken: the database's are
    [Test] public void WhatTheLlmSaysIsTouched_IsNotTaken()
        => Assert.Fail("Not implemented");

    [Test] public void AWholeList_WithNoColumnNamed_Warns() => Assert.Fail("Not implemented");
    [Test] public void AColumnTheTableLacks_InAWholeList_StopsTheBuild() => Assert.Fail("Not implemented");
}
