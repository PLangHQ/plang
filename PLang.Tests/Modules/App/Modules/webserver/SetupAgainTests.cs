namespace PLang.Tests.App.Modules.webserver;

/// <summary>The <c>on start</c> goal taken again when it changes, while the server runs. A change is a new <c>.pr</c> written
/// whole between two requests.</summary>
public class SetupAgainTests : ServerFixture
{
    // all of it holds from one request on, within a second or two; an event runs once for a request, and a setting taken
    // out is what it was before anybody set it
    [Test]
    [Arguments("a route more")]
    [Arguments("a route less")]
    [Arguments("another goal for a route")]
    [Arguments("another before request")]
    [Arguments("a setting taken out")]
    public async Task AChangedSetup_IsTaken(string change) => Assert.Fail("Not implemented");

    // a goal the setup calls built anew: it runs again. One only a page calls: it doesn't, and the page has the new goal
    [Test]
    [Arguments("a goal the setup calls", true)]
    [Arguments("a goal only a page calls", false)]
    public async Task OnlyAGoalThatRanInTheSetup_RunsItAgain(string goal, bool again) => Assert.Fail("Not implemented");

    // the old one answers, the error channel says why once for each change, and once it is put right the new one is taken
    [Test]
    [Arguments("it throws")]
    [Arguments("its .pr doesn't read")]
    [Arguments("its .pr is gone")]
    public async Task ASetupThatFails_LeavesTheOldOne_UntilItIsPutRight(string broken) => Assert.Fail("Not implemented");

    // many requests while it changes: it runs once; no 404 for a route in both; never the new route without the new
    // before request; none waits for the setup
    [Test]
    public async Task ManyRequestsWhileItChanges_SeeOneSetupOrTheOther_AndNoneWaits() => Assert.Fail("Not implemented");

    // a request running while it changes ends with the events and settings it began with, after request too
    [Test]
    public async Task ARequestThatRuns_EndsWithTheSetupItBeganWith() => Assert.Fail("Not implemented");

    // what the old setup started in parallel is stopped once the last of its requests has ended; the new setup's runs
    [Test]
    public async Task WhatTheOldSetupStarted_IsStopped_AfterItsLastRequest() => Assert.Fail("Not implemented");

    // a route added on the running server stays, by the app and by a page's goal; at the setup's address it is the one
    // that answers; a setup's route removed on the running server is back
    [Test]
    [Arguments("added by the app")]
    [Arguments("added by a page's goal")]
    [Arguments("added at an address the setup has")]
    [Arguments("a setup's route removed")]
    public async Task WhatWasDoneOnTheRunningServer_AfterASetupAgain(string done) => Assert.Fail("Not implemented");

    // on start call X size=%size%, %size% another by then: the setup is given what it was given at the start
    [Test]
    public async Task TheSetupAgain_IsGivenWhatItWasGivenAtTheStart() => Assert.Fail("Not implemented");

    // another http.port or connection.concurrent: the error channel says it takes a restart and the server goes on; the
    // same as before: nothing
    [Test]
    [Arguments("http.port", true)]
    [Arguments("connection.concurrent", true)]
    [Arguments("the same as before", false)]
    public async Task WhatIsReadAsThePortsOpen_TakesARestart_AndIsSaid(string setting, bool said) => Assert.Fail("Not implemented");

    // the new setup stops the server: it stops
    [Test]
    public async Task ASetupAgainThatStopsTheServer_StopsIt() => Assert.Fail("Not implemented");

    // held memory after 200 changes, against after 20: doesn't grow
    [Test, NotInParallel]
    public async Task HeldMemory_DoesntGrowWithChanges() => Assert.Fail("Not implemented");
}
