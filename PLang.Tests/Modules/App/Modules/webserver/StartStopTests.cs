namespace PLang.Tests.App.Modules.webserver;

/// <summary>Where a server listens, when its port opens and closes, and whose its routes, events and settings are.</summary>
public class StartStopTests
{
    // no host: it listens on the loopback address only
    [Test]
    public async Task WithNoHost_ItListensOnThisMachineOnly() => Assert.Fail("Not implemented");

    [Test]
    [Arguments(true, 443)]
    [Arguments(false, 8080)]
    public async Task WithNoPort_ItIs443WithACertificate_Else8080(bool certificate, int port) => Assert.Fail("Not implemented");

    // a connection to the port is refused while and after the failing `on start` goal, and no server is left to be named
    [Test]
    public async Task WhenOnStartFails_ThePortNeverOpens_AndNoServerIsLeft() => Assert.Fail("Not implemented");

    // another Host header than the server's: %!user.path.url% holds the server's name, never the header's
    [Test]
    public async Task TheAddressNeverTakesItsNameFromTheHostHeader() => Assert.Fail("Not implemented");

    // on a real port: a request of one second is running; it is answered whole, and a new one isn't taken
    [Test]
    public async Task Stop_LetsWhatRunsFinish_AndTakesNothingNew() => Assert.Fail("Not implemented");

    // on a real port, stop.wait set small: a request longer than it is cut when the wait is over, and stop ends
    [Test]
    public async Task Stop_CutsWhatRunsPastTheWait() => Assert.Fail("Not implemented");

    // a running plang process with a request in it: the request is answered, then the process ends in order
    [Test]
    [Arguments("SIGINT")]
    [Arguments("SIGTERM")]
    public async Task ASignalToPlang_AnswersTheRunningRequest_ThenEnds(string signal) => Assert.Fail("Not implemented");

    // on a real port: the goal that started the server has ended, and the server still answers until it is stopped
    [Test]
    public async Task TheAppStaysUp_UntilTheServerStops() => Assert.Fail("Not implemented");

    // two servers in one app: a route, an event and a setting of one are never the other's
    [Test]
    [Arguments("route")]
    [Arguments("event")]
    [Arguments("setting")]
    public async Task TwoServersInOneApp_ShareNothing(string what) => Assert.Fail("Not implemented");
}
