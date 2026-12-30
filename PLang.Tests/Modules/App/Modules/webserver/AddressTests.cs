namespace PLang.Tests.App.Modules.webserver;

/// <summary>One address, however it is written: the route, the event and the goal all ask the same path.</summary>
public class AddressTests
{
    // each written to the socket as it stands: with `before request to /order/**` bound, the event runs, or the answer
    // is a 400. Never the goal without the event
    [Test]
    [Arguments("/order//5")]
    [Arguments("/ORDER/5")]
    [Arguments("/order/5/")]
    [Arguments("/order%2F5")]
    [Arguments("/x/../order/5")]
    [Arguments("/order/%35")]
    public async Task AnAddressUnderAGuardedFolder_RunsTheEvent_OrIsA400(string written) => Assert.Fail("Not implemented");

    // written to the socket as it stands: 400, and no request app is made
    [Test]
    [Arguments("/%00")]
    [Arguments("/%zz")]
    [Arguments("/..")]
    [Arguments("/a\\b")]
    public async Task AnAddressThatCantBeOnePath_IsA400_NoAppMade(string written) => Assert.Fail("Not implemented");

    [Test]
    [Arguments("/order", true)]
    [Arguments("/order/", true)]
    [Arguments("/ORDER/x", true)]
    [Arguments("/orders", false)]
    public async Task APatternCoversTheFolderItNames_WhateverTheCase(string address, bool runs) => Assert.Fail("Not implemented");

    // /product/new, /product/%id%(number) and /product/%name%: /product/new is the first's, /product/5 the second's,
    // /product/abc the third's
    [Test]
    [Arguments("new id name")]
    [Arguments("new name id")]
    [Arguments("id new name")]
    [Arguments("id name new")]
    [Arguments("name new id")]
    [Arguments("name id new")]
    public async Task TheMostExactRouteWins_InWhateverOrderTheyWereAdded(string order) => Assert.Fail("Not implemented");

    // the same address and method replaces the route; the same address with another method stands beside it
    [Test]
    public async Task TheSameAddressAndMethod_Replaces_AnotherMethodStandsBeside() => Assert.Fail("Not implemented");

    // `add route` refuses, and the error names the value
    [Test]
    [Arguments("/u/%Identity%", "Identity")]
    [Arguments("/u/%MyIdentity%", "MyIdentity")]
    [Arguments("/u/%!user%", "!user")]
    [Arguments("/u/%!x%", "!x")]
    [Arguments("/u/%a.b%", "a.b")]
    [Arguments("/u/%a[0]%", "a[0]")]
    [Arguments("/u/%id%/%id%", "id")]
    public async Task AValueWithoutAPlainNameOfItsOwn_IsRefused(string address, string named) => Assert.Fail("Not implemented");

    // a variable that holds "/one": the route answers at /one
    [Test]
    public async Task AnAddressFromAVariable_IsWhatItHolds() => Assert.Fail("Not implemented");

    // a variable never set: the step's own missing-variable error, naming it
    [Test]
    public async Task AnAddressFromAVariableNeverSet_IsTheStepsMissingVariable() => Assert.Fail("Not implemented");

    // a variable that holds "one": refused, the message says an address begins with /
    [Test]
    public async Task AnAddressThatDoesNotBeginWithASlash_IsRefused() => Assert.Fail("Not implemented");

    // add static route ["/a", %extra%]: both addresses answer
    [Test]
    public async Task AListOfAddresses_TakesOneFromAVariable() => Assert.Fail("Not implemented");

    [Test]
    [Arguments("5", 200, "5")]
    [Arguments("-5", 200, "-5")]
    [Arguments("5.5", 200, "5.5")]
    [Arguments("9999999999999999999999999999999999999999", 404, "")]
    public async Task ANumberInThePath_IsANumber_OrA404(string value, int status, string given) => Assert.Fail("Not implemented");

    // /u/caf%C3%A9 gives %name% as café
    [Test]
    public async Task ATextInThePath_IsDecoded() => Assert.Fail("Not implemented");

    // on a real port: 100 requests run while routes are added and removed; each is answered by the routes as they were
    // before or after a change, and none errors
    [Test]
    public async Task RoutesChangedWhileRequestsRun_NoRequestErrors() => Assert.Fail("Not implemented");
}
