namespace PLang.Tests.App.Modules.webserver;

/// <summary>Which static route answers an address, and what a route takes.</summary>
public class StaticRouteTests : ServerFixture
{
    // /img/**, /img/*, /img/icon-*.png, /img/logo.png, and /** beside a goal's /product/%id%: the most exact one
    // answers, whatever order they were added in (each route tells itself apart by its cache)
    [Test]
    [Arguments("as written")]
    [Arguments("backwards")]
    [Arguments("the widest in the middle")]
    public async Task TheMostExactRoute_Answers_WhateverTheOrder(string order) => Assert.Fail("Not implemented");

    // the most exact route has no such file, a wider one has: 404, no other route is asked
    [Test]
    public async Task TheMostExactRouteHasNoSuchFile_Is404() => Assert.Fail("Not implemented");

    // a POST is a 405 that says GET and HEAD
    [Test]
    public async Task APostToAStaticAddress_Is405_SayingGetAndHead() => Assert.Fail("Not implemented");

    // a HEAD gets the headers alone, with the file's length
    [Test]
    public async Task AHead_GetsTheHeadersAndTheLength_AndNoBody() => Assert.Fail("Not implemented");

    // the same static address added again with another cache: the later one holds
    [Test]
    public async Task TheSameAddressAddedAgain_TheLaterCacheHolds() => Assert.Fail("Not implemented");

    // removed: 404
    [Test]
    public async Task ARemovedStaticRoute_Is404() => Assert.Fail("Not implemented");
}
