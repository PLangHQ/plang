namespace PLang.Tests.App.Modules.db;

/// <summary>
/// Setup runs each step once. A data source's setup goal runs at the database's first write, on the call stack of the
/// step that needed it; create, alter and drop run nowhere but there and in Setup.
/// </summary>
public class SetupRunTests
{
    // an ordinary call of UserTables stops at its first create table, and nothing is made
    [Test] public void CallingASetupGoal_StopsAtItsFirstCreate() => Assert.Fail("Not implemented");

    // an event on each step, whose goal says drop table, while a database is being set up
    [Test] public void AnEventsDrop_WhileADatabaseIsSetUp_IsRefused() => Assert.Fail("Not implemented");

    [Test] public void AGoalNamedSetup_SentToTheApp_NeverRuns() => Assert.Fail("Not implemented");

    // one database, its setup run once, both rows
    [Test] public void TwoFirstWritesAtOnce_MakeOneDatabase() => Assert.Fail("Not implemented");

    // the setup goal has an insert, and an event on each step inserts into the same database: the setup runs once,
    // nothing hangs, and the rows are there
    [Test] public void AnEventsWriteDuringSetup_TakesPartAndNeverStartsItAgain() => Assert.Fail("Not implemented");

    // in Setup: loud, what ran before it stays, and the next start goes on from the failed step
    [Test] public void AFailingSetupStep_IsLoud_AndTheNextStartGoesOnFromIt() => Assert.Fail("Not implemented");

    // in a user's setup goal: loud, nothing of that run is saved, and it's tried again at that database's next use
    [Test] public void AFailingStepInAUsersSetupGoal_SavesNothing_AndIsTriedAgain() => Assert.Fail("Not implemented");

    // the main database's folder deleted and the app started again: its tables are made again, the config file
    // Setup wrote isn't
    [Test] public void ADeletedMainDatabase_GetsItsTablesAgain_ButNoOtherStepRunsAgain() => Assert.Fail("Not implemented");

    // a setup step whose text is changed is a new step: it runs, and the build warned
    [Test] public void AChangedSetupStep_Runs_AndTheBuildWarned() => Assert.Fail("Not implemented");

    // a column added, dropped, and added again with the same words: all three run, and the column is there
    [Test] public void TwoStepsWithTheSameWords_AreTwoSteps() => Assert.Fail("Not implemented");

    // create data source with its path changed, and the app started again: the row in the system database says the
    // new path, and there is one row
    [Test] public void AChangedCreateDataSource_TakesTheOldRowsPlace() => Assert.Fail("Not implemented");

    // a table and a column that are there already: a warning for each, and Setup goes on
    [Test] public void WhatIsThereAlready_WarnsForEach() => Assert.Fail("Not implemented");

    // the table that is there lacks a column the step names
    [Test] public void ATableThatIsThereAndLacksAColumn_TheWarningNamesIt() => Assert.Fail("Not implemented");
}
