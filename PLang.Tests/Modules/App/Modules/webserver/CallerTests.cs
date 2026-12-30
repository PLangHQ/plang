namespace PLang.Tests.App.Modules.webserver;

/// <summary>Who is asking: nobody, until somebody signs; and each request's caller its own.</summary>
public class CallerTests : ServerFixture
{
    // %!user.identity% and %Identity% are empty in a goal run as User and in one run as System; %MyIdentity% is the app's
    [Test]
    [Arguments("User")]
    [Arguments("System")]
    public async Task NobodySigned_TheIdentityIsEmpty_TheAppsIsItsOwn(string actor)
    {
        // the apps on this folder open one store, as on disk: the app's identity is in it
        await AsOneTest();
        var mine = await Held("MyIdentity");
        await Assert.That(mine).IsNotNull().And.IsNotEmpty();
        await Saved("Who", "output.write(Data=\"[%!user.identity%][%Identity%][%MyIdentity%]\")");
        await Saved("Page", $"goal.call(Name=\"Who\", Actor={actor.ToLowerInvariant()})");
        var server = await Serve("route.add(Path=\"/who\", Goal=goal.call(Name=\"Page\"))");

        var (status, body) = await Get(server, "/who");

        await Assert.That(status).IsEqualTo(200);
        await Assert.That(body).IsEqualTo($"[][][{mine}]");
    }

    // set %!user.identity% = "x" is refused, read only
    [Test]
    public async Task TheCallersIdentity_CantBeWritten()
    {
        await Saved("Page",
            "variable.set(Name=%!user.identity%, Value=\"x\"); on.error(Recovery=[output.write(Data=\"refused: %!error.message%\")])",
            "output.write(Data=\"[%!user.identity%]\")");
        var server = await Serve("route.add(Path=\"/who\", Goal=goal.call(Name=\"Page\"))");

        var (_, body) = await Get(server, "/who");

        await Assert.That(body).Contains("refused: ").And.Contains("identity").And.EndsWith("[]");

        var here = await Run("variable.set(Name=%!user.identity%, Value=\"x\")");
        await Assert.That(here.Success).IsFalse();
        await Assert.That(here.Error!.Message).Contains("read only").Or.Contains("read-only");
    }

    // two requests at the same time, each sending its own: neither sees the other's
    [Test]
    [Arguments("data")]
    [Arguments("cookie")]
    [Arguments("header")]
    [Arguments("ip")]
    public async Task TwoRequestsAtOnce_EachHasItsOwn(string member) => Assert.Fail("Not implemented");
}
