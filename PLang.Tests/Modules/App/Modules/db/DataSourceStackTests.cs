namespace PLang.Tests.App.Modules.db;

/// <summary>
/// Which data source a step uses follows the call stack: the one it names, else the one set nearest to it, else data.
/// Never a guess.
/// </summary>
public class DataSourceStackTests
{
    // the goal sets none and only the users' databases have the table
    [Test] public void CalledUnderAUser_ReadsThatUsers() => Assert.Fail("Not implemented");

    // stops, names the data source that has it, and nothing is read
    [Test] public void CalledWithNothingSet_Stops_AndNamesTheDataSourceThatHasIt() => Assert.Fail("Not implemented");

    // the name got its value when set ran
    [Test] public void TheVariableChangedAfterSet_StillTheFirstCustomers() => Assert.Fail("Not implemented");

    // a goal called in parallel keeps what held when it was called, also when its caller then sets another
    [Test] public void AParallelCall_KeepsWhatItWasCalledWith() => Assert.Fail("Not implemented");

    [Test] public void AGoalCalledOnAnotherActor_HasItsCallers() => Assert.Fail("Not implemented");

    // the caller's next step is on its own, however the called goal that set one ended
    [Test] public void AfterTheCalledGoalFails_AndTheCallerHandlesIt_TheCallerIsOnItsOwn() => Assert.Fail("Not implemented");
    [Test] public void AfterTheCalledGoalIsCancelled_TheCallerIsOnItsOwn() => Assert.Fail("Not implemented");
    [Test] public void AfterTheCalledGoalRunsOutOfTime_TheCallerIsOnItsOwn() => Assert.Fail("Not implemented");

    // an event on each step whose goal inserts into log, a table both have
    [Test] public void AnEventsGoal_WithNothingSaid_WritesInTheStepsDataSource() => Assert.Fail("Not implemented");
    [Test] public void AnEventsGoal_SayingInDataSourceData_WritesInTheMainOne() => Assert.Fail("Not implemented");

    // set data source, an ask that waits, and the goal goes on in a new run from its snapshot
    [Test] public void AfterAnAskThatWaited_TheGoalIsOnTheSameUsers() => Assert.Fail("Not implemented");

    // a sub app, started from a goal on users/5, with a users/%user.id% of its own: on its own data, and nothing of
    // its maker's is read or written
    [Test] public void ASubApp_BeginsOnItsOwnData_AndTouchesNothingOfItsMakers() => Assert.Fail("Not implemented");
}
