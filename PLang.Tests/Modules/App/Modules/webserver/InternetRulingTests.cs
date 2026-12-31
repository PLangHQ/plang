namespace PLang.Tests.App.Modules.webserver;

/// <summary>What a server on the internet also holds to: this machine's names, backups of what is never sent, another
/// server's key, and connections that say nothing.</summary>
public class InternetRulingTests : ServerFixture
{
    // https for this machine only: no Strict-Transport-Security
    [Test]
    [Arguments("localhost")]
    [Arguments("127.0.0.1")]
    public async Task HttpsForThisMachine_SaysNoStrictTransportSecurity(string host) => Assert.Fail("Not implemented");

    // under /**: a backup of a key, a goal or a .pr is never sent; a backup of anything else is
    [Test]
    [Arguments("privkey.pem.bak", 404)]
    [Arguments("key.pem~", 404)]
    [Arguments("Start.goal.old", 404)]
    [Arguments("Start.goal.bak~", 404)]
    [Arguments("a.pr.tmp", 404)]
    [Arguments("privkey.pem.orig", 404)]
    [Arguments("key.pem.save", 404)]
    [Arguments("PRIVKEY.PEM.BAK", 404)]
    [Arguments("notes.bak", 200)]
    public async Task ABackupOfWhatIsNeverSent_IsNeverSent(string name, int status) => Assert.Fail("Not implemented");

    // a second server of the same app, under /**: the first one's key, called tls.txt, is a 404
    [Test]
    public async Task AnotherServersKey_IsNeverSent() => Assert.Fail("Not implemented");

    // a connection that says nothing is closed after what the setting says, on each port: the setting is 30 s, looked at
    // and not waited for
    [Test]
    [Arguments("the https port")]
    [Arguments("the plain port")]
    public async Task ASilentConnection_HasThirtySeconds(string port) => Assert.Fail("Not implemented");

    // the plain port closes the connection when it has answered
    [Test]
    public async Task ThePlainPort_ClosesWithItsAnswer() => Assert.Fail("Not implemented");
}
