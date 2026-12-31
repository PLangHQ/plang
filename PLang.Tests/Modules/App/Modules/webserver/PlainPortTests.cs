namespace PLang.Tests.App.Modules.webserver;

/// <summary>The plain port, and <c>www.</c>: both only send to the one https address.</summary>
public class PlainPortTests : ServerFixture
{
    // 308 to https://plang.test:<port> with the path and query as they came; a POST's body isn't read
    [Test]
    [Arguments("GET", "/a/b?x=1&y=%20")]
    [Arguments("HEAD", "/a/b?x=1&y=%20")]
    [Arguments("GET", "/no/route")]
    [Arguments("POST", "/a/b")]
    public async Task ThePlainPort_Sends308_ToTheSamePathAndQuery(string method, string target) => Assert.Fail("Not implemented");

    // written to a socket: never sent to another host than the server's own
    [Test]
    [Arguments("//evil.test/x")]
    [Arguments("/\\evil.test")]
    [Arguments("http://evil.test/x")]
    public async Task ThePlainPort_NeverSendsToAnotherHost(string target) => Assert.Fail("Not implemented");

    // an address that doesn't read: 400
    [Test]
    public async Task OnThePlainPort_AnAddressThatDoesntRead_Is400() => Assert.Fail("Not implemented");

    // with before request, before request to /**, and after request bound: none runs, and no app is made
    [Test]
    public async Task ARedirectToHttps_RunsNoEvent_AndMakesNoApp() => Assert.Fail("Not implemented");

    // port 443: 80; port 8443: none; port 8443 with the setting: the setting's; no certificate: none. Asked of a made up
    // IWebserver, so no test needs port 80
    [Test]
    [Arguments(443, true, null, 80)]
    [Arguments(8443, true, null, null)]
    [Arguments(8443, true, 8081, 8081)]
    [Arguments(8080, false, null, null)]
    public async Task WhichPlainPortIsAskedFor(int port, bool certificate, int? setting, int? plain) => Assert.Fail("Not implemented");

    // the server runs, and the error channel names the port
    [Test]
    public async Task ATakenPlainPort_TheServerRuns_AndItIsSaid() => Assert.Fail("Not implemented");

    // both ports are closed
    [Test]
    public async Task Stop_ClosesBothPorts() => Assert.Fail("Not implemented");

    // over https, written to a socket: 308 to the server's own host, the path and query kept
    [Test]
    [Arguments("plang.test", "www.plang.test")]
    [Arguments("plang.test", "WWW.Plang.Test:<port>")]
    [Arguments("www.plang.test", "plang.test")]
    public async Task OverHttps_WwwOrNot_Is308_ToTheServersHost(string host, string asked) => Assert.Fail("Not implemented");
}
