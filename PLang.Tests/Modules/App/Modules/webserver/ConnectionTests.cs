namespace PLang.Tests.App.Modules.webserver;

/// <summary>How many connections a server holds, and what it keeps of them.</summary>
public class ConnectionTests : ServerFixture
{
    // connection.concurrent 2: a third visitor is closed with no answer; once one leaves, the next is answered
    [Test]
    public async Task OverTheConnectionLimit_IsClosed_UntilOneLeaves() => Assert.Fail("Not implemented");

    // held memory after 3,000 https connections, each a new one, against after 300: doesn't grow
    [Test, NotInParallel]
    public async Task HeldMemory_DoesntGrowWithTheConnections() => Assert.Fail("Not implemented");
}
