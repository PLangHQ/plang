namespace PLang.Tests.App.Modules.webserver;

/// <summary>The certificate and its key: read by the step that starts the server, read again when they change, and the key
/// never sent. Every one of them is made as the test runs.</summary>
public class CertificateTests : ServerFixture
{
    // the certificate and its middle one in one file: https answers, and the visitor is sent both
    [Test]
    public async Task ACertificateWithItsMiddleOne_SendsBoth() => Assert.Fail("Not implemented");

    // the step fails naming the file, nothing of the key is in the error, and no port is open
    [Test]
    [Arguments("a certificate that isn't there")]
    [Arguments("a certificate the app may not read")]
    [Arguments("a file that is no certificate")]
    [Arguments("no key named")]
    [Arguments("a key to another certificate")]
    [Arguments("a key locked with a password")]
    public async Task ACertificateThatCantBeUsed_FailsTheStep(string broken) => Assert.Fail("Not implemented");

    // the server starts, and the error channel says it once
    [Test]
    [Arguments("run out")]
    [Arguments("not good yet")]
    [Arguments("for another name")]
    public async Task ACertificateOnlyABrowserMinds_StartsTheServer_AndIsSaidOnce(string what) => Assert.Fail("Not implemented");

    // renewed while it runs: the new one within a second or so (asked until it is there); the old one until the two fit;
    // the old one for one that doesn't read and one that is gone. Said once for a change, not at each connection
    [Test]
    [Arguments("both files")]
    [Arguments("the certificate first, the key a moment later")]
    [Arguments("one that doesn't read")]
    [Arguments("one that is gone")]
    public async Task ARenewedCertificate_IsTakenWhenItFits(string renewal) => Assert.Fail("Not implemented");

    // the file is a link moved to another file: in the app, the new one; out of the app with no permission, the old one,
    // nobody asked, and the error channel names the place that needs the permission
    [Test]
    [Arguments("in the app")]
    [Arguments("out of the app")]
    public async Task ACertificateThatIsALink_IsFollowedWhereItMayBe(string moved) => Assert.Fail("Not implemented");

    // under `add static route "/**"`: the key's address, another way to write it, a link to it, and the key a renewal
    // brought: 404
    [Test]
    [Arguments("its address")]
    [Arguments("another way to write it")]
    [Arguments("a link to it")]
    [Arguments("after a renewal")]
    public async Task TheServersKey_IsNeverSent(string asked) => Assert.Fail("Not implemented");
}
