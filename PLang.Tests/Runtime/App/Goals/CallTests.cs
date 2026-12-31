using Make = global::PLang.Tests.Shared.Make;

namespace PLang.Tests.App.Goals;

/// <summary>
/// goal.call and where what it can't hand back goes: a failure reported to an actor's error channel (its fallback, an
/// error goal channel), a goal channel's message, parameters given as one dict, and an older .pr.
/// </summary>
public class CallTests
{
    private global::app.@this _app = null!;
    private System.IO.MemoryStream _errors = null!;

    [Before(Test)]
    public void Setup()
    {
        _app = global::PLang.Tests.Parent.App("/tmp/call-" + System.Guid.NewGuid().ToString("N")[..8]).Testing();
        _errors = new System.IO.MemoryStream();
        _app.actor.list.User.Channel.Register(new global::app.channel.type.stream.@this(_app.actor.list.User.Channel,
            global::app.channel.list.@this.Error, _errors, global::app.channel.ChannelDirection.Output, ownsStream: false)
        { Mime = "text/plain", Framed = true });
    }

    [After(Test)]
    public async Task Cleanup() => await _app.DisposeAsync();

    private global::app.actor.context.@this Ctx => _app.actor.list.User.Context;

    private async Task<global::app.goal.@this> Load(string name, params Make.StepDef[] steps)
    {
        var goal = await global::PLang.Tests.Shared.RealGoalLoad.ViaChannel(_app, Make.Goal(Ctx, name, "/" + name + ".goal", steps));
        _app.goal.list.Add(goal);
        return goal;
    }

    private global::app.goal.step.action.@this Set(string name, object? value)
        => Make.Action(Ctx, "variable", "set", Make.Param(Ctx, "Name", name, "variable"), ("Value", value));

    [Test]
    public async Task AnErrorChannelThatCantTakeIt_FallsBackToTheSystems()
    {
        var closed = new System.IO.MemoryStream();
        closed.Dispose();
        _app.actor.list.User.Channel.Register(new global::app.channel.type.stream.@this(_app.actor.list.User.Channel,
            global::app.channel.list.@this.Error, closed, global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain" });
        var system = new System.IO.MemoryStream();
        _app.actor.list.System.Channel.Register(new global::app.channel.type.stream.@this(_app.actor.list.System.Channel,
            global::app.channel.list.@this.Error, system, global::app.channel.ChannelDirection.Output, ownsStream: false)
        { Mime = "text/plain", Framed = true });

        await Ctx.Actor.Channel.Report(Ctx.Error(new global::app.error.@this("nobody waited", "Unwaited", 500)));

        await Assert.That(System.Text.Encoding.UTF8.GetString(system.ToArray())).Contains("nobody waited");
    }

    // an error goal channel's goal gets the failure as %!data%, which says itself where it failed
    [Test]
    public async Task AnErrorGoalChannel_GetsTheFailureAndWhereItFailed()
    {
        var fails = await Load("Fails", Make.Step("throw it", Make.Action(Ctx, "error", "throw", ("Message", "it broke"), ("Key", "Broke"))));
        await Load("Shown",
            Make.Step("keep it", Set("failure", "%!data%")),
            Make.Step("set seen goal", Set("seenGoal", "%failure.goal.name%")),
            Make.Step("set seen step", Set("seenStep", "%failure.step.text%")),
            Make.Step("set seen message", Set("seenMessage", "%failure.message%")),
            Make.Step("set seen key", Set("seenKey", "%failure.key%")));
        await _app.actor.list.User.Channel.Set(await Make.GoalChannel(global::app.channel.list.@this.Error,
            Make.Call(Ctx, "Shown"), _app.actor.list.User));

        var failed = await fails.Start(Ctx);
        await failed.IsFailure();
        await Ctx.Actor.Channel.Report(failed);

        await Assert.That((await (await Ctx.Variable.Get("seenGoal")).Value())?.ToString()).IsEqualTo("Fails");
        await Assert.That((await (await Ctx.Variable.Get("seenStep")).Value())?.ToString()).IsEqualTo("throw it");
        await Assert.That((await (await Ctx.Variable.Get("seenMessage")).Value())?.ToString()).IsEqualTo("it broke");
        await Assert.That((await (await Ctx.Variable.Get("seenKey")).Value())?.ToString()).IsEqualTo("Broke");
    }

    // a value written to a goal channel is %!data% itself
    [Test]
    public async Task AGoalChannel_GetsAWrittenValueAsData()
    {
        await Load("Shown", Make.Step("set seen", Set("seen", "%!data%")));
        await _app.actor.list.User.Channel.Set(await Make.GoalChannel(global::app.channel.list.@this.Output,
            Make.Call(Ctx, "Shown"), _app.actor.list.User));

        await (await Ctx.Actor.Channel.Get(global::app.channel.list.@this.Output)!.Write(Ctx.Ok("hello"))).IsSuccess();

        await Assert.That((await (await Ctx.Variable.Get("seen")).Value())?.ToString()).IsEqualTo("hello");
    }

    // the parameters given as one value at run — a dict, each entry a named row (what an agent asked for)
    [Test]
    public async Task ParametersGivenAsADict_BindEachEntry()
    {
        await Ctx.Variable.Set("asked", new Dictionary<string, object?> { ["city"] = "Reykjavik", ["days"] = 3 });
        await Load("Weather", Make.Step("set got", Set("got", "%city% for %days%")));
        var caller = await Load("Caller", Make.Step("call Weather with %asked%",
            Make.Action(Ctx, "goal", "call", ("Name", "Weather"),
                Make.Param(Ctx, "Parameter", "%asked%", new global::app.type.@this("list", template: new global::app.type.item.template.kind.plang.@this())))));

        await (await caller.Start(Ctx)).IsSuccess();

        await Assert.That((await (await Ctx.Variable.Get("got")).Value())?.ToString()).IsEqualTo("Reykjavik for 3");
    }

    // a variable that holds one value at run, where the named rows go, refuses the call saying the form — never binds
    // it as nothing
    [Test]
    public async Task ParametersGivenAsOneValue_RefuseTheCall()
    {
        await Ctx.Variable.Set("asked", "Reykjavik");
        await Load("Weather", Make.Step("set got", Set("got", "%city%")));
        var caller = await Load("Caller", Make.Step("call Weather with %asked%",
            Make.Action(Ctx, "goal", "call", ("Name", "Weather"),
                Make.Param(Ctx, "Parameter", "%asked%", new global::app.type.@this("list", template: new global::app.type.item.template.kind.plang.@this())))));

        var ran = await caller.Start(Ctx);

        await Assert.That(ran.Success).IsFalse();
        await Assert.That(ran.Error!.Key).IsEqualTo("ParameterUnnamed");
        await Assert.That(ran.Error!.Message).Contains("=>: %asked%}]: %asked% alone").And.DoesNotContain("Reykjavik");
    }

    // a plain list slot given a dict holds it as its one row — only a goal call reads a dict's entries as its rows
    [Test]
    public async Task APlainListGivenADict_HoldsItAsOne()
    {
        var ctx = Ctx;
        var dict = ctx.Ok(global::app.type.item.@this.Create(new Dictionary<string, object?> { ["a"] = 1 }, ctx));
        var held = dict.Peek();
        var asList = await dict.Value<global::app.type.item.list.@this>();
        await Assert.That(asList!.CountRaw).IsEqualTo(1);
        await Assert.That(ReferenceEquals(asList.Items(ctx).Single().Peek(), held)).IsTrue();
    }

    [Test]
    public async Task AnOlderPr_ThatSaysWaitForExecution_StillReads()
    {
        var pr = """{"name":"Old","path":"/Old.goal","step":[{"index":0,"text":"a","code":[],"waitForExecution":true}]}""";
        var goal = await global::PLang.Tests.Shared.RealGoalLoad.Read(_app, pr);
        await Assert.That(goal.Step[0].Text).IsEqualTo("a");
    }
}
