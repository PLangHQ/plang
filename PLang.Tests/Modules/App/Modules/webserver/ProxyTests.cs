namespace PLang.Tests.App.Modules.webserver;

/// <summary>What a proxy's headers say of who asks: believed only from one the app named.</summary>
public class ProxyTests : ServerFixture
{
    // believed in nothing: %!user.ip% is who connected, .proxy is empty
    [Test]
    public async Task FromAnAddressNobodyNamed_TheHeadersSayNothing() => Assert.Fail("Not implemented");

    // the last address that isn't a named proxy; the proxy's own when none reads; .proxy is who connected
    [Test]
    [Arguments("2.2.2.2", "2.2.2.2")]
    [Arguments("1.1.1.1, 2.2.2.2", "2.2.2.2")]
    [Arguments("2.2.2.2, 10.0.0.2", "2.2.2.2")]
    [Arguments("1.1.1.1|2.2.2.2", "2.2.2.2")]
    [Arguments("2001:db8::1", "2001:db8::1")]
    [Arguments("2.2.2.2:5000", "2.2.2.2")]
    [Arguments("[2001:db8::1]:5000", "2001:db8::1")]
    [Arguments("nonsense", "127.0.0.1")]
    [Arguments("", "127.0.0.1")]
    public async Task FromANamedProxy_WhoAskedIsTheLastThatIsNoProxy(string forwarded, string ip) => Assert.Fail("Not implemented");

    // one address, a list, a network: each holds. 127.0.0.1 also names a visitor that arrives as ::ffff:127.0.0.1
    [Test]
    [Arguments("one address")]
    [Arguments("a list")]
    [Arguments("a network")]
    [Arguments("an address that arrives mapped into v6")]
    public async Task TheProxySetting_TakesAnAddressAListOrANetwork(string written) => Assert.Fail("Not implemented");

    // abc: the step that sets it fails
    [Test]
    public async Task AProxySettingThatIsNoAddress_FailsTheStep() => Assert.Fail("Not implemented");

    // X-Forwarded-Proto: https to a server with no certificate: from a named proxy a cookie is Secure and
    // Strict-Transport-Security is there; from one nobody named, neither
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ForwardedHttps_IsBelievedOnlyFromANamedProxy(bool named) => Assert.Fail("Not implemented");

    // any Host from a named proxy is answered
    [Test]
    public async Task FromANamedProxy_AnyHostIsAnswered() => Assert.Fail("Not implemented");
}
