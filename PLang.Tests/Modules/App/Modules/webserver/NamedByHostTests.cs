namespace PLang.Tests.App.Modules.webserver;

/// <summary>A step names a server by its host: the build takes the host, since only the run knows which servers there are,
/// and a run with none by that host says so.</summary>
public class NamedByHostTests : ServerFixture
{
    [Test]
    public async Task TheBuildTakesAHost_AndTheRunSaysNoneRuns()
    {
        var action = (await Goal("Start", "webserver.stop(Webserver=\"plang.is\")")).Step[0].Code.Items().First();
        var (handler, error) = await action.Bind(Ctx);
        await Assert.That(error).IsNull();

        await Assert.That((await ((global::app.module.IClass)handler!).Parse()).Select(declined => declined.Message).ToList()).IsEmpty();

        var webserver = ((global::app.module.webserver.Stop)handler!).Webserver;
        var given = await webserver.Given();
        await Assert.That(given.Error?.Key).IsEqualTo("WebserverNotFound");
        await Assert.That(given.Error!.Message).Contains("plang.is");
    }

    // a running server is named by its host, or by its host and port; of two at one host, only with the port
    [Test]
    public async Task ARunningServer_IsNamedByItsHost()
    {
        await Saved("Page", "output.write(Data=\"here\")");
        var server = await Serve();

        await (await Run(Route("/one", "Page", ", Webserver=\"localhost\""))).IsSuccess();
        await (await Run(Route("/two", "Page", $", Webserver=\"localhost:{server.Port}\""))).IsSuccess();
        await Assert.That(await Get(server, "/one")).IsEqualTo((200, "here"));
        await Assert.That(await Get(server, "/two")).IsEqualTo((200, "here"));

        var other = await Serve();
        await Assert.That((await Run(Route("/three", "Page", ", Webserver=\"localhost\""))).Error?.Key).IsEqualTo("WebserverAmbiguous");
        await (await Run(Route("/three", "Page", $", Webserver=\"localhost:{other.Port}\""))).IsSuccess();
        await Assert.That((await Get(server, "/three")).Status).IsEqualTo(404);
        await Assert.That(await Get(other, "/three")).IsEqualTo((200, "here"));
    }

    // a server at a number of version 6 is named by it, bare and in [ ], and with its port
    [Test]
    [Arguments("::1")]
    [Arguments("[::1]")]
    [Arguments("[::1]:<port>")]
    public async Task AVersion6Server_IsNamedByItsNumber(string named)
    {
        var server = await ServeAt("::1", []);
        var port = server.Port.ToInt32();

        await Assert.That(server.ToString()).IsEqualTo($"[::1]:{port}");
        await (await Run($"webserver.stop(Webserver=\"{named.Replace("<port>", $"{port}")}\")")).IsSuccess();

        await Assert.That(await Connects(System.Net.IPAddress.IPv6Loopback, port)).IsFalse();
    }
}
