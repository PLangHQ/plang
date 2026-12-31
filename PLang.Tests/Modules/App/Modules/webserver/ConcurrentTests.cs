namespace PLang.Tests.App.Modules.webserver;

/// <summary>How many requests run at once: <c>request.concurrent</c> and <c>request.wait</c>.</summary>
public class ConcurrentTests : ServerFixture
{
    // two at a time and three that run long: two run, the third when one ends, and those that wait go in the order they came
    [Test]
    public async Task OverTheLimit_Waits_AndGoesInTheOrderItCame() => Assert.Fail("Not implemented");

    // nobody ends within request.wait: 503 with Retry-After: 1, no goal, no app, and an error in the numbers
    [Test]
    public async Task WaitingTooLong_Is503_RunsNothing_AndCountsAsAnError() => Assert.Fail("Not implemented");

    // all turns taken: these need none and are answered at once
    [Test]
    [Arguments("a file with no event on it")]
    [Arguments("an address with no route")]
    [Arguments("a post from another website's page")]
    public async Task WhatRunsNoGoal_WaitsForNoTurn(string asked) => Assert.Fail("Not implemented");

    // films with a guard, going out to slow visitors: a page is answered, since a turn is held while the guard runs only
    [Test]
    public async Task AFileBeingSent_HoldsNoTurn() => Assert.Fail("Not implemented");

    // a visitor who leaves while waiting, a server that stops while some wait: their goal never runs, and those who wait
    // get a 503
    [Test]
    [Arguments("the visitor leaves")]
    [Arguments("the server stops")]
    public async Task ARequestThatStopsWaiting_NeverRunsItsGoal(string why) => Assert.Fail("Not implemented");

    // the turn is given back: when the goal throws, when it is cut for its time, when what it started in parallel ends
    [Test]
    [Arguments("it throws")]
    [Arguments("its time is up")]
    [Arguments("work in parallel")]
    public async Task TheTurn_IsGivenBack(string how) => Assert.Fail("Not implemented");
}
