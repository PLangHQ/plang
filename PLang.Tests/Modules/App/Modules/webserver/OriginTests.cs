namespace PLang.Tests.App.Modules.webserver;

/// <summary>A page of another website: what it may send here, and what it may read.</summary>
public class OriginTests : ServerFixture
{
    // no Origin, or the server's own: the goal runs
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task APostFromNowhereElse_RunsTheGoal(bool ownOrigin) => Assert.Fail("Not implemented");

    // 403, the goal doesn't run, and the error channel says which website asked
    [Test]
    [Arguments("POST", "https://evil.test")]
    [Arguments("PUT", "https://evil.test")]
    [Arguments("DELETE", "https://evil.test")]
    [Arguments("POST", "null")]
    [Arguments("POST", "the right host, another port")]
    public async Task AnotherWebsitesWrite_Is403_AndSaid(string method, string origin) => Assert.Fail("Not implemented");

    // the goal runs, and nothing in the answer lets that page read it
    [Test]
    public async Task AnotherWebsitesGet_Runs_AndCantBeRead() => Assert.Fail("Not implemented");

    // Allow-Origin says that website and never *, Allow-Credentials true, Vary has Origin
    [Test]
    [Arguments("a GET", 200)]
    [Arguments("a POST", 200)]
    [Arguments("a file", 200)]
    [Arguments("no route", 404)]
    [Arguments("too big", 413)]
    [Arguments("a goal that fails", 500)]
    public async Task ANamedWebsite_MayReadEveryAnswer(string asked, int status) => Assert.Fail("Not implemented");

    // OPTIONS before a POST from a named website: 204 with the address's methods and the headers asked for, no goal, no
    // event and no app
    [Test]
    public async Task AnOptionsFromANamedWebsite_Is204_AndRunsNothing() => Assert.Fail("Not implemented");

    // from another website: as an OPTIONS is answered today, and nothing lets it through
    [Test]
    public async Task AnOptionsFromAnotherWebsite_LetsNothingThrough() => Assert.Fail("Not implemented");

    // an address with no route: 404
    [Test]
    public async Task AnOptionsForNoRoute_Is404() => Assert.Fail("Not implemented");

    // the setting's way of writing a website doesn't matter; another host or scheme is another website
    [Test]
    [Arguments("HTTPS://App.Plang.Test/", "https://app.plang.test", true)]
    [Arguments("https://app.plang.test:443", "https://app.plang.test", true)]
    [Arguments("https://app.plang.test", "https://app.plang.test.evil.test", false)]
    [Arguments("https://app.plang.test", "http://app.plang.test", false)]
    public async Task AWebsiteIsNamedByItsSchemeHostAndPort(string named, string asking, bool same) => Assert.Fail("Not implemented");

    // the step that sets it fails, and says what to write
    [Test]
    [Arguments("*")]
    [Arguments("app.plang.test")]
    public async Task AnOriginSettingThatIsNoAddress_FailsTheStep(string written) => Assert.Fail("Not implemented");
}
