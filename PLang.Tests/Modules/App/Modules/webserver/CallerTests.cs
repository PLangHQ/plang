namespace PLang.Tests.App.Modules.webserver;

/// <summary>Who is asking: nobody, until somebody signs; and each request's caller its own.</summary>
public class CallerTests
{
    // %!user.identity% and %Identity% are empty in a goal run as User and in one run as System; %MyIdentity% is the app's
    [Test]
    [Arguments("User")]
    [Arguments("System")]
    public async Task NobodySigned_TheIdentityIsEmpty_TheAppsIsItsOwn(string actor) => Assert.Fail("Not implemented");

    // set %!user.identity% = "x" is refused, read only
    [Test]
    public async Task TheCallersIdentity_CantBeWritten() => Assert.Fail("Not implemented");

    // two requests at the same time, each sending its own: neither sees the other's
    [Test]
    [Arguments("data")]
    [Arguments("cookie")]
    [Arguments("header")]
    [Arguments("ip")]
    public async Task TwoRequestsAtOnce_EachHasItsOwn(string member) => Assert.Fail("Not implemented");
}
