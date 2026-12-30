namespace PLang.Tests.App.Modules.webserver;

/// <summary>A step names a server by its host: the build takes the host, since only the run knows which servers there are,
/// and a run with none by that host says so.</summary>
public class NamedByHostTests : variable.NeverSetFixture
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
}
