namespace PLang.Tests.App.Modules.webserver;

/// <summary>A <c>before request</c> that ends with a status of 400 or more ends the request.</summary>
public class GuardStatusTests : ServerFixture
{
    // 400 and over: the request ends there with that status; 200, 302 set by hand, 399: the page runs
    [Test]
    [Arguments(400, false)]
    [Arguments(403, false)]
    [Arguments(500, false)]
    [Arguments(200, true)]
    [Arguments(302, true)]
    [Arguments(399, true)]
    public async Task AGuardsStatusFrom400_EndsTheRequest(int status, bool pageRuns) => Assert.Fail("Not implemented");

    // what it wrote is what the visitor gets; wrote nothing: the status and its words, as when the server refuses
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task TheVisitorGets_WhatTheGuardWrote_OrTheStatusesWords(bool wrote) => Assert.Fail("Not implemented");

    // before a file: it isn't sent
    [Test]
    public async Task AGuardsStatus_KeepsAFileFromBeingSent() => Assert.Fail("Not implemented");

    // two guards, the first 403 and the second 200: 403, and the second doesn't start
    [Test]
    public async Task TheFirstGuardThatRefuses_IsTheAnswer() => Assert.Fail("Not implemented");

    // set response status 403 and then cancel it: 403, and the page doesn't run
    [Test]
    public async Task AStatusThenCancel_IsThatStatus() => Assert.Fail("Not implemented");

    // only before request ends on a status: a before goal or before action guard that says 403 lets the page run
    [Test]
    [Arguments("before goal")]
    [Arguments("before action")]
    public async Task AnotherGuardsStatus_DoesntEndTheRequest(string guard) => Assert.Fail("Not implemented");

    // after request runs when a guard ended it, and sees the status
    [Test]
    [Arguments("by a status")]
    [Arguments("by cancel it")]
    public async Task AfterRequest_RunsWhenAGuardEndedIt(string how) => Assert.Fail("Not implemented");
}
