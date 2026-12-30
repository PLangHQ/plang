namespace PLang.Tests.App.Modules.webserver;

/// <summary>What a request gets back: what its goal writes, or a status alone.</summary>
public class OutTests : ServerFixture
{
    // a text goes as text, a dict as json, each saying it is utf-8; a goal that writes nothing is a 200 with nothing
    [Test]
    [Arguments("output.write(Data=\"café\")", "text/plain; charset=utf-8", "café")]
    [Arguments("output.write(Data={\"a\": 1})", "application/json; charset=utf-8", "{\"a\":1}")]
    [Arguments("output.write(Data=[1, 2])", "application/json; charset=utf-8", "[1,2]")]
    [Arguments("variable.set(Name=%n%, Value={\"a\": \"b\"}); output.write(Data=%n%)", "application/json; charset=utf-8", "{\"a\":\"b\"}")]
    [Arguments("output.write(Data=5)", "text/plain; charset=utf-8", "5")]
    [Arguments("output.write(Data=%!user.path%)", "text/plain; charset=utf-8", "/page")]
    [Arguments("variable.set(Name=%x%, Value=1)", null, "")]
    public async Task WhatAGoalWrites_IsItsAnswer(string step, string? content, string body)
    {
        await Saved("Page", step);
        var server = await Serve(Route("/page", "Page"));

        using var answer = await Client.GetAsync(Url(server, "/page"));

        await Assert.That((int)answer.StatusCode).IsEqualTo(200);
        await Assert.That(answer.Content.Headers.ContentType?.ToString()).IsEqualTo(content);
        await Assert.That((await answer.Content.ReadAsStringAsync()).Replace(" ", "").Replace("\n", "")).IsEqualTo(body);
    }

    // a thrown error's status is the visitor's; any other is a 500, whatever its own is. Neither says anything else, and
    // the error, whole, is on the app's error channel
    [Test]
    [Arguments("error.throw(Message=\"made-up-reason\", Status=409)", 409, "made-up-reason")]
    [Arguments("error.throw(Message=\"made-up-reason\")", 400, "made-up-reason")]
    [Arguments("goal.call(Name=\"ThereIsNoSuchGoal\")", 500, "ThereIsNoSuchGoal")]
    [Arguments("output.write(Data=%missing%)", 500, "missing")]
    public async Task AnError_IsItsStatusAlone_AndWholeOnTheErrorChannel(string step, int status, string whole)
    {
        await Saved("Page", step);
        using var said = new System.IO.MemoryStream();
        var user = App.actor.list.User;
        user.Channel.Register(new global::app.channel.type.stream.@this(user.Channel, global::app.channel.list.@this.Error, said,
            global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain" });
        var server = await Serve(Route("/page", "Page"));

        var raw = await RawGet(server, "/page");

        await Assert.That(Status(raw)).IsEqualTo(status);
        await Assert.That(raw).DoesNotContain(whole);
        await Assert.That(raw).EndsWith("\r\n\r\n").Because("the answer is its status alone");
        await Until(() => System.Text.Encoding.UTF8.GetString(said.ToArray()).Contains(whole), "the error on the channel");
    }

    // another method than the route's is refused, saying those the address takes; nothing of an app is made
    [Test]
    public async Task AnotherMethod_IsA405_SayingWhichThereAre()
    {
        await Saved("Page", "output.write(Data=\"ran\")");
        var server = await Serve(Route("/page", "Page"), Route("/page", "Page", ", Method=POST, Unsigned=true"));

        var answer = await Asked(server, "DELETE", "/page");

        await Assert.That(answer.Status).IsEqualTo(405);
        await Assert.That(answer.Allow!.Split(", ").Order()).IsEquivalentTo(new[] { "GET", "HEAD", "POST" });
        await Assert.That(await MakesAnApp(server, "DELETE", "/page")).IsFalse();
    }

    // an error a goal only throws on is what it was: a goal that isn't there is the app's own trouble, whoever throws it
    [Test]
    public async Task AnErrorThrownOn_IsA500_AsItWas()
    {
        await Saved("Page", "goal.call(Name=\"ThereIsNoSuchGoal\"); on.error(Recovery=[error.throw(Data=%!error%)])");
        var server = await Serve(Route("/page", "Page"));

        await Assert.That(await Get(server, "/page")).IsEqualTo((500, ""));
    }

    // `start webserver` alone: it runs, and has no address yet
    [Test]
    public async Task WithNoOnStartGoal_ItRuns_AndEveryAddressIsA404()
    {
        var started = await Run("webserver.start(Port=0)");
        await Assert.That(started.Success).IsTrue().Because(Why(started));
        var server = (global::app.module.webserver.type.webserver.@this)(await started.Value())!;

        await Assert.That(await Get(server, "/")).IsEqualTo((404, ""));
    }

    // a key with no certificate is refused, never a server without https
    [Test]
    public async Task AKeyWithNoCertificate_IsRefused()
        => await Assert.That((await Run("webserver.start(Port=0, Key=\"made-up.pem\")")).Error?.Key).IsEqualTo("CertificateMissing");

    // `add static route "/a", %extra%`: the list holds each address, one from a variable as the variable holds it
    [Test]
    public async Task AStaticRoutesList_TakesAVariable()
    {
        await Ctx.Variable.Set("extra", "/b");
        var action = (await Goal("Start", "route.static(Path=[\"/a\", %extra%])")).Step[0].Code.Items().First();
        var (handler, error) = await action.Bind(Ctx);
        await Assert.That(error).IsNull();

        var list = await ((global::app.module.route.Static)handler!).Path.Value();
        var addresses = new List<string>();
        foreach (var address in list!.Items())
            addresses.Add((await (await address.Named(Ctx)).Value())!.Text);

        await Assert.That(addresses).IsEquivalentTo(new[] { "/a", "/b" });
    }
}
