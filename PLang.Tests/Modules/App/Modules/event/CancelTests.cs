namespace PLang.Tests.App.actions.EventTests;

/// <summary><c>cancel it</c>: every goal up to the event ends, and what the event came before doesn't happen.</summary>
public class CancelTests
{
    // nothing after it runs, in any goal up to the event, and what the event came before doesn't happen
    [Test]
    [Arguments("a step after it")]
    [Arguments("three goals down")]
    [Arguments("in a foreach")]
    [Arguments("in an if")]
    [Arguments("in an on error goal")]
    public async Task ACancel_EndsEveryGoalUpToTheEvent(string where) => Assert.Fail("Not implemented");

    // each is stopped, with the value cancel it gave as its answer; the goal around it goes on
    [Test]
    [Arguments("a request")]
    [Arguments("a goal")]
    [Arguments("a goal being loaded")]
    [Arguments("a step")]
    [Arguments("an action")]
    [Arguments("a variable is set")]
    [Arguments("an item is added to a list")]
    [Arguments("a channel is written to")]
    [Arguments("a channel is read")]
    [Arguments("a channel asks")]
    [Arguments("the app starts")]
    public async Task ACancel_StopsWhatItCameBefore_AndGivesItsValue(string before) => Assert.Fail("Not implemented");

    // bound straight on the event, with no goal: the same
    [Test]
    public async Task ACancelBoundWithNoGoal_StopsTheSame() => Assert.Fail("Not implemented");

    // two events before one thing and the first cancels: the second doesn't start
    [Test]
    public async Task TheFirstEventCancels_TheSecondDoesntStart() => Assert.Fail("Not implemented");

    // in an after event: the event's goals end there; what happened stays, and so does its result
    [Test]
    public async Task ACancelAfter_EndsTheEventsGoals_AndKeepsWhatHappened() => Assert.Fail("Not implemented");

    // an event inside an event: a guard's own file.read has a before that cancels; the read is cancelled, the guard goes on
    [Test]
    public async Task ACancelInAnEventInsideAnEvent_EndsOnlyTheInnerOne() => Assert.Fail("Not implemented");

    // with no event running: an error that says there is nothing to cancel, 400
    [Test]
    [Arguments("in a goal")]
    [Arguments("in an on error clause")]
    [Arguments("in a goal a guard started in parallel")]
    public async Task ACancelWithNoEventRunning_IsRefused(string where) => Assert.Fail("Not implemented");

    // a value that can't be read: that error, and nothing is cancelled
    [Test]
    public async Task AValueThatCantBeRead_IsItsError_AndCancelsNothing() => Assert.Fail("Not implemented");

    // a return whose levels end inside the event's goals: the event says nothing, and what it came before happens
    [Test]
    public async Task AReturnThatEndsInsideTheEvent_CancelsNothing() => Assert.Fail("Not implemented");

    // a return with levels to pass the event cancels as cancel it does; the goal it came before counts as one level, and
    // what is left goes on up
    [Test]
    [Arguments("before a goal")]
    [Arguments("before a step")]
    public async Task AReturnThatPassesTheEvent_Cancels_AndGoesOnUp(string before) => Assert.Fail("Not implemented");

    // the same in an after event: goes on up
    [Test]
    public async Task AReturnThatPassesAnAfterEvent_GoesOnUp() => Assert.Fail("Not implemented");

    // a redirect inside an event inside a request: ends the whole request
    [Test]
    public async Task ARedirectInAnEventInARequest_EndsTheRequest() => Assert.Fail("Not implemented");
}
