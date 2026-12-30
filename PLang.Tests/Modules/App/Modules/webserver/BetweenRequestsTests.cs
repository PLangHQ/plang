namespace PLang.Tests.App.Modules.webserver;

/// <summary>Nothing of one request is there for the next, and the server holds no more for having answered many.</summary>
public class BetweenRequestsTests
{
    // a variable one request sets, and %user% from LoadUser, are not there in the next
    [Test]
    [Arguments("a variable")]
    [Arguments("what LoadUser set")]
    public async Task WhatOneRequestSets_TheNextDoesNotSee(string set) => Assert.Fail("Not implemented");

    // `cache for 10 min` on a page's step: two requests run it twice (a request's cache is its own)
    [Test]
    public async Task ACachedStepInAPage_RunsForEachRequest() => Assert.Fail("Not implemented");

    // on a real port: what is held after 3,000 requests is what was held after 300
    [Test]
    public async Task HeldMemory_DoesNotGrowWithRequests() => Assert.Fail("Not implemented");

    // %!webserver% in a request's app is the server, and %!webserver.setting.request.size% there is its setting
    [Test]
    [Arguments("%!webserver%")]
    [Arguments("%!webserver.setting.request.size%")]
    public async Task InARequestsApp_WebserverIsTheServer(string variable) => Assert.Fail("Not implemented");
}
