namespace PLang.Tests.App.Modules.webserver;

/// <summary>Which names a server answers to; each request is written to a socket.</summary>
public class ServerNameTests : ServerFixture
{
    // 421, and no goal runs and no file is sent
    [Test]
    [Arguments("Host: evil.test")]
    [Arguments("Host: plang.test.evil.test")]
    [Arguments("Host: www.www.plang.test")]
    [Arguments("Host: 127.0.0.1")]
    [Arguments("Host: plang.test@evil.test")]
    [Arguments("Host: plang.test\r\nHost: evil.test")]
    [Arguments("")]
    public async Task AnotherName_Is421(string header) => Assert.Fail("Not implemented");

    // the target's own host counts as the Host does: GET https://evil.test/x with Host: plang.test sends nothing
    [Test]
    public async Task AnotherNameInTheFirstLine_IsNotAnswered() => Assert.Fail("Not implemented");

    // plang.test. is answered
    [Test]
    public async Task ItsNameWithADotAtTheEnd_IsAnswered() => Assert.Fail("Not implemented");

    // a server with no host takes localhost and this machine's own numbers, with a port and without; 421 for any other
    [Test]
    [Arguments("localhost", 200)]
    [Arguments("localhost:<port>", 200)]
    [Arguments("127.0.0.1", 200)]
    [Arguments("127.0.0.1:<port>", 200)]
    [Arguments("[::1]", 200)]
    [Arguments("[::1]:<port>", 200)]
    [Arguments("evil.test", 421)]
    public async Task WithNoHost_OnlyThisMachinesNames(string asked, int status) => Assert.Fail("Not implemented");

    // host 0.0.0.0: any name is answered, and none is a www.
    [Test]
    [Arguments("evil.test")]
    [Arguments("www.evil.test")]
    [Arguments("127.0.0.1")]
    public async Task Host0000_AnswersAnyName_AndSendsNoneOn(string asked) => Assert.Fail("Not implemented");
}
