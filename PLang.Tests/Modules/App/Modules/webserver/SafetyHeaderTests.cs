namespace PLang.Tests.App.Modules.webserver;

/// <summary>The headers every answer carries so a browser stays careful.</summary>
public class SafetyHeaderTests : ServerFixture
{
    // nosniff and SAMEORIGIN on each
    [Test]
    [Arguments("a page", 200)]
    [Arguments("a file", 200)]
    [Arguments("a redirect", 302)]
    [Arguments("no route", 404)]
    [Arguments("too big", 413)]
    [Arguments("a goal that fails", 500)]
    [Arguments("a goal past its time", 503)]
    public async Task EveryAnswer_HasTheSafetyHeaders(string asked, int status) => Assert.Fail("Not implemented");

    // Strict-Transport-Security max-age=2592000 over https; not over http, not on the plain port's 308
    [Test]
    [Arguments("https", true)]
    [Arguments("http", false)]
    [Arguments("the plain port", false)]
    public async Task StrictTransportSecurity_IsSaidOverHttpsOnly(string over, bool there) => Assert.Fail("Not implemented");

    // set in a goal, and in a file's guard: that one, once, and the others as they were
    [Test]
    [Arguments("a goal")]
    [Arguments("a file's guard")]
    public async Task ASafetyHeaderTheProgramSets_IsSaidOnce(string where) => Assert.Fail("Not implemented");
}
