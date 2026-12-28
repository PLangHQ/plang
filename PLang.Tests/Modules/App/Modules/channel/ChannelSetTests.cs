namespace PLang.Tests.App.Modules.channel;

/// <summary>
/// channel.set holds a goal.call action; the channel runs that call as itself for each message.
/// </summary>
public class ChannelSetTests
{
    private global::app.@this _app = null!;

    [Before(Test)]
    public void Setup()
    {
        _app = global::PLang.Tests.Parent.App("/app").Testing();
        _app.goal.list.Add(new global::app.goal.@this(_app.type.list)
        {
            Name = "LogIt",
            Path = global::app.type.item.path.@this.Resolve("/LogIt.goal", _app.actor.list.User.Context)
        });
    }

    [After(Test)]
    public async Task Cleanup() => await _app.DisposeAsync();

    [Test]
    public async Task Set_HeldCall_RegistersAChannelThatRunsIt()
    {
        var ctx = _app.actor.list.User.Context;
        // the goal copies what was written and its argument into variables that reach the caller: what was written
        // first, before another action answers
        _app.goal.list.Add(await RealGoalLoad.ViaChannel(_app, Make.Goal(ctx, "SeeIt",
            Make.Step("set %seenMessage% = %!data%, set %seenLevel% = %level%",
                Make.Action(ctx, "variable", "set", Make.Param(ctx, "Name", "seenMessage", "variable"), Make.Param(ctx, "Value", "%!data%", "variable")),
                Make.Action(ctx, "variable", "set", Make.Param(ctx, "Name", "seenLevel", "variable"), Make.Param(ctx, "Value", "%level%", "variable"))))));
        var call = Make.Call(ctx, "SeeIt", ("level", "debug"));
        var action = new global::app.module.channel.Set(ctx)
        {
            Name = ctx.Text("logger"),
            Goal = call,
        };

        await (await action.Start()).IsSuccess();
        var channel = ctx.Actor!.Channel.Get("logger") as global::app.channel.type.goal.@this;
        await Assert.That(channel).IsNotNull();
        await Assert.That(channel!.Goal).IsSameReferenceAs(call);

        // A message runs the call as itself — its own argument binds.
        await (await channel.Write(ctx.Ok("hello"))).IsSuccess();
        await Assert.That((await (await ctx.Variable.Get("seenLevel"))!.Value())?.RawText).IsEqualTo("debug");
        await Assert.That((await (await ctx.Variable.Get("seenMessage"))!.Value())?.RawText).IsEqualTo("hello");
        // the argument ends with the run, and what was written is under no other name
        await Assert.That((await ctx.Variable.Get("level")).IsInitialized).IsFalse();
        await Assert.That((await ctx.Variable.Get("message")).IsInitialized).IsFalse();
    }

    // What the step doesn't give, the channel decides: its own defaults, and — unnamed — a channel called
    // "output" writes out while any other goes both ways.
    [Test]
    public async Task Set_WithNothingGiven_TheChannelKeepsItsOwnDefaults_AndItsNameDecidesTheDirection()
    {
        var ctx = _app.actor.list.User.Context;
        await (await new global::app.module.channel.Set(ctx)
            { Name = ctx.Text("output"), Goal = Make.Call(ctx, "LogIt") }.Start()).IsSuccess();
        await (await new global::app.module.channel.Set(ctx)
            { Name = ctx.Text("chat"), Goal = Make.Call(ctx, "LogIt"),
              Direction = (global::app.type.item.choice.@this<global::app.channel.ChannelDirection>)global::app.channel.ChannelDirection.Input, Buffer = (global::app.type.item.number.@this)65536 }.Start()).IsSuccess();

        var output = (global::app.channel.type.goal.@this)ctx.Actor!.Channel.Get("output")!;
        var chat = (global::app.channel.type.goal.@this)ctx.Actor!.Channel.Get("chat")!;
        await Assert.That(output.Direction).IsEqualTo(global::app.channel.ChannelDirection.Output);
        await Assert.That(output.Buffer).IsEqualTo(4096L);
        await Assert.That(output.Timeout).IsEqualTo(System.TimeSpan.FromSeconds(30));
        await Assert.That(output.Mime.ToString()).IsEqualTo("text/plain");
        await Assert.That(output.Signing).IsEqualTo("auto");
        await Assert.That(chat.Direction).IsEqualTo(global::app.channel.ChannelDirection.Input);
        await Assert.That(chat.Buffer).IsEqualTo(65536L);
    }

    [Test]
    public async Task Set_HeldCallToMissingGoal_FailsOnTheMessage()
    {
        var ctx = _app.actor.list.User.Context;
        var action = new global::app.module.channel.Set(ctx)
        {
            Name = ctx.Text("logger"),
            Goal = Make.Call(ctx, "NoSuchGoal"),
        };
        await (await action.Start()).IsSuccess();

        var channel = (global::app.channel.type.goal.@this)ctx.Actor!.Channel.Get("logger")!;
        var result = await channel.Write(ctx.Ok("hello"));

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("GoalNotFound");
    }

    // Settings missing a required one are refused when the channel is born, naming what's missing — never held
    // as a dict that fails later as "not a channel".
    [Test]
    public async Task SettingsWithoutTheirGoal_AreRefused_AsGoalChannelIncomplete()
    {
        var ctx = _app.actor.list.User.Context;
        // the goal channel's type as channel.set asks for it: a kind of channel, {channel, goal}
        var channel = ctx.App.type.list[typeof(global::app.channel.type.goal.@this)];

        var born = await channel.Create(ctx.Dict().Set("Name", "logger"), ctx);

        await born.IsFailure();
        await Assert.That(born.Error!.Key).IsEqualTo("GoalChannelIncomplete");
        await Assert.That(born.Error.Message).Contains("needs its Goal");
    }

    // a channel can't encrypt yet, nor sign with a key of its own: a step that names one is refused, and the channel
    // that stood under the name still stands
    [Test]
    [Arguments("Encryption=%key%", "EncryptNotSupported")]
    [Arguments("Signing=%key%", "SignNotSupported")]
    public async Task Set_WithAKeyItCantUse_IsRefused_BeforeAnythingIsRegistered(string option, string key)
    {
        var ctx = _app.actor.list.User.Context;
        await ctx.Variable.Set("key", "secret");
        await (await (await ctx.Action("channel.set(Name=\"logger\", Goal=goal.call(Name=\"LogIt\"))")).Start(ctx)).IsSuccess();
        var before = ctx.Actor!.Channel.Get("logger");

        var set = await (await ctx.Action($"channel.set(Name=\"logger\", Goal=goal.call(Name=\"LogIt\"), {option})")).Start(ctx);

        await set.IsFailure();
        await Assert.That(set.Error!.Key).IsEqualTo(key);
        await Assert.That(set.Error.Message).Contains("logger");
        await Assert.That(ctx.Actor.Channel.Get("logger")).IsSameReferenceAs(before);
    }

    // channel.remove: a registered channel goes;a default one is the boot invariant's (replaced, never
    // removed); one not there is NotFound.
    [Test]
    public async Task Remove_TakesARegisteredChannel_RefusesADefault_AndOneNotThere()
    {
        var ctx = _app.actor.list.User.Context;
        global::app.module.channel.Remove Of(string name) => new(ctx) { Name = ctx.Text(name) };
        await (await new global::app.module.channel.Set(ctx)
            { Name = ctx.Text("logger"), Goal = Make.Call(ctx, "LogIt") }.Start()).IsSuccess();

        await (await Of("logger").Start()).IsSuccess();
        await Assert.That(ctx.Actor!.Channel.Get("logger")).IsNull();

        var output = await Of("output").Start();
        await output.IsFailure();
        await Assert.That(output.Error!.Key).IsEqualTo("ChannelInvariantViolation");

        var missing = await Of("nope").Start();
        await missing.IsFailure();
        await Assert.That(missing.Error!.Key).IsEqualTo("ChannelNotFound");
    }
}
