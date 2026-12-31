using app.module.on;

namespace PLang.Tests.App.actions.EventTests;

// on.event binds a call on a moment, reached by its path (%!app.type.goal.on.start%), and answers the event; the call
// reads %!event% (the running event, with %!event!item% and %!event!data% for this run) — on the frame the moment came
// in, for exactly as long as the call runs. on.unbind takes the event off; on.cancel, from a call bound before a moment,
// cancels it with a value.
public class OnEventTests
{
    private global::app.@this _app = null!;

    [Before(Test)]
    public void Setup() => _app = global::PLang.Tests.Parent.App("/test").Testing();

    [After(Test)]
    public async Task Cleanup() => await _app.DisposeAsync();

    private global::app.actor.context.@this Ctx => _app.actor.list.User.Context;

    // A program's on.event step, run: the path resolves the way a .pr's does.
    private async Task<global::app.data.@this> On(string eventPath, string when, string goal, params (string, object?)[] args)
        => await Make.Action(Ctx, "on", "event", ("Event", eventPath), ("When", when), ("Action", Make.Call(Ctx, goal, args))).Start(Ctx);

    private async Task<global::app.@event.@this> Bind(string eventPath, string when, string goal, params (string, object?)[] args)
    {
        var bound = await On(eventPath, when, goal, args);
        await bound.IsSuccess();
        return (global::app.@event.@this)bound.Peek();
    }

    private Goal Goal(string name, params Make.StepDef[] steps)
    {
        var goal = Make.Goal(Ctx, name, steps);
        _app.goal.list.Add(goal);
        return goal;
    }

    // An error event holding an on.error clause: an action failing with its key, which has no clause of its own, is
    // recovered and runs again by itself; a failure with another key passes by, the action's error as it was.
    [Test]
    [Arguments("GoalNotFound", true)]
    [Arguments("SomethingElse", false)]
    public async Task AnErrorEvent_HoldingAClause_RecoversAndRunsTheActionAgain(string key, bool recovered)
    {
        Goal("Exists", Keep("ran", "yes"));
        Goal("Fix", Make.Step("set %target% = Exists",
            Make.Action(Ctx, "variable", "set", Make.Param(Ctx, "Name", "target", "variable"), ("Value", "Exists"))));
        await Ctx.Variable.Set("target", "Missing");
        var clause = Make.Action(Ctx, "on", "error", ("Key", key), ("Order", "GoalFirst"), ("RetryCount", 1),
            Make.Recovery(Ctx, Make.Call(Ctx, "Fix")));
        var bound = await Make.Action(Ctx, "on", "event", ("Event", "%!app.type.action.on.error%"), ("When", "before"),
            ("Action", clause)).Start(Ctx);
        await bound.IsSuccess();
        await Assert.That(bound.Peek()).IsTypeOf<global::app.@event.clause.@this>();
        var run = Goal("Run", Make.Step("call %target%", Make.Action(Ctx, "goal", "call",
            ("Name", "%target%"), ("Allow", new List<object> { "Missing", "Exists" }))));

        var result = await run.Start(Ctx);

        if (recovered)
        {
            await result.IsSuccess();
            await Assert.That((await Value("ran"))?.ToString()).IsEqualTo("yes");
        }
        else
        {
            await Assert.That(result.Error?.Key).IsEqualTo("GoalNotFound");
            await Assert.That((await Ctx.Variable.Get("ran")).IsInitialized).IsFalse();
        }
    }

    // A handler that keeps what it read: %name% = the value at %path%
    private Make.StepDef Keep(string name, string path)
        => Make.Step($"set %{name}% = {path}", Make.Action(Ctx, "variable", "set", Make.Param(Ctx, "Name", name, "variable"), ("Value", path)));

    private async Task<object?> Value(string name) => await (await Ctx.Variable.Get(name)).Value();

    // a variable is a name whether or not it holds anything: its moments are bound before its first set, by its path
    // through the app's variables, and that first set runs what was bound
    [Test]
    public async Task AVariablesSet_BoundBeforeItsFirstSet_ByItsPath_RunsOnTheFirstSet()
    {
        Goal("Log", Keep("logged", "yes"));
        await Assert.That((await Ctx.Variable.Get("count")).IsInitialized).IsFalse();

        var @event = await Bind("%!app.variable[\"count\"].on.set%", "after", "Log");
        await Ctx.Variable.Set("count", 1);

        await Assert.That(@event.Item).IsTypeOf<global::app.type.item.variable.@this>();
        await Assert.That((await Value("logged"))?.ToString()).IsEqualTo("yes");
    }

    [Test]
    public async Task BeforeEachGoal_BindsOnTheGoalTypesStart_ForThisActor()
    {
        var binding = await Bind("%!app.type.goal.on.start%", "before", "Log");

        // held by the binding actor, in a goal's list, never on the type entry
        var goal = Goal("Some");
        var before = (await _app.actor.list.User.@event.On(goal)).before;
        await Assert.That(before.Count).IsEqualTo(1);
        await Assert.That((await _app.actor.list.System.@event.On(goal)).before.Count).IsEqualTo(0);
        await Assert.That(before[0]).IsSameReferenceAs(binding);
        await Assert.That(binding.Actor).IsSameReferenceAs(_app.actor.list.User);
    }

    // A program's "each goal" sees its app's own goals, never plang's system goals: a goal of the app calls one under
    // /system/, and the call bound before each goal heard only the app's.
    [Test]
    public async Task BeforeEachGoal_FiresForTheAppsGoals_NotPlangsSystemGoals()
    {
        Goal("Log", Keep("last", "%!event!item.name%"));
        _app.goal.list.Add(Make.Goal(Ctx, "Sys", "/system/Sys.goal", Keep("ran", "true")));
        var run = Goal("Run", Make.Step("call Sys", Make.Call(Ctx, "/system/Sys")));
        await Bind("%!app.type.goal.on.start%", "before", "Log");

        await (await run.Start(Ctx)).IsSuccess();

        await Assert.That((await Value("ran"))?.ToString()).IsEqualTo("true");
        await Assert.That((await Value("last"))?.ToString()).IsEqualTo("Run");
    }

    // So do "each step" and "each action": a system goal's steps and actions are none of the app's.
    [Test]
    public async Task BeforeEachStep_FiresForTheAppsSteps_NotASystemGoals()
    {
        Goal("Log", Keep("last", "%!event!item.text%"));
        _app.goal.list.Add(Make.Goal(Ctx, "Sys", "/system/Sys.goal", Keep("ran", "true")));
        var run = Goal("Run", Make.Step("call Sys", Make.Call(Ctx, "/system/Sys")));
        await Bind("%!app.type.step.on.start%", "before", "Log");

        await (await run.Start(Ctx)).IsSuccess();

        await Assert.That((await Value("ran"))?.ToString()).IsEqualTo("true");
        await Assert.That((await Value("last"))?.ToString()).IsEqualTo("call Sys");
    }

    [Test]
    public async Task BeforeEachAction_FiresForTheAppsActions_NotASystemGoals()
    {
        Goal("Log", Keep("last", "%!event!item.name%"));
        // read as a .pr is, so each action knows the step it is in
        _app.goal.list.Add(await RealGoalLoad.ViaChannel(_app, Make.Goal(Ctx, "Sys", "/system/Sys.goal", Keep("ran", "true"))));
        var run = Goal("Run", Make.Step("call Sys", Make.Call(Ctx, "/system/Sys")));
        await Bind("%!app.type.action.on.start%", "before", "Log");

        await (await run.Start(Ctx)).IsSuccess();

        await Assert.That((await Value("ran"))?.ToString()).IsEqualTo("true");
        await Assert.That((await Value("last"))?.ToString()).IsEqualTo("call");
    }

    // An event bound on a system goal by its name runs inside it whatever event.setting.goal is: naming the goal is the
    // intent (`before goal /system/error/show, call X`).
    [Test]
    public async Task BeforeASystemGoal_NamedItself_RunsUnderApp()
    {
        Goal("Log", Keep("last", "%!event!item.name%"));
        var sys = Make.Goal(Ctx, "Sys", "/system/Sys.goal", Keep("ran", "true"));
        _app.goal.list.Add(sys);
        await Bind("%!app.goal[\"/system/Sys\"].on.start%", "before", "Log");

        await (await sys.Start(Ctx)).IsSuccess();

        await Assert.That((await Value("last"))?.ToString()).IsEqualTo("Sys");
    }

    // Under app, in one run inside a system goal: the event bound on that goal by name runs, "before each goal" doesn't —
    // it runs for Named, the named event's call, an app goal, and never for Sys.
    [Test]
    public async Task InASystemGoal_UnderApp_ANamedEventRuns_AndEachGoalDoesnt()
    {
        Goal("Named", Keep("named", "yes"));
        Goal("Each", Keep("each", "%!event!item.name%"));
        var sys = Make.Goal(Ctx, "Sys", "/system/Sys.goal", Keep("ran", "true"));
        _app.goal.list.Add(sys);
        await Bind("%!app.type.goal.on.start%", "before", "Each");
        await Bind("%!app.goal[\"/system/Sys\"].on.start%", "before", "Named");

        await (await sys.Start(Ctx)).IsSuccess();

        await Assert.That((await Value("named"))?.ToString()).IsEqualTo("yes");
        await Assert.That((await Value("each"))?.ToString()).IsEqualTo("Named");
    }

    [Test]
    public async Task BindingOneItemsEvent_LeavesEveryOtherItemUnbound()
    {
        // an event on file.read runs in file.read's list alone
        await Bind("%!app.module.file.read.on.start%", "before", "Log");

        var events = _app.actor.list.User.@event;
        await Assert.That((await events.On(_app.Module("file")["read"]!)).before.Count).IsEqualTo(1);
        await Assert.That((await events.On(_app.Module("file")["save"]!)).before.Count).IsEqualTo(0);
        await Assert.That((await events.On(_app.Module("output")["write"]!)).before.Count).IsEqualTo(0);
        await Assert.That((await _app.actor.list.System.@event.On(_app.Module("file")["read"]!)).before.Count).IsEqualTo(0);
    }

    // An event bound on a whole module runs for each of its actions, and for no other module's.
    [Test]
    public async Task BindingAModulesEvent_RunsForEachOfItsActions()
    {
        await Bind("%!app.module.file.on.start%", "before", "Log");

        var events = _app.actor.list.User.@event;
        await Assert.That((await events.On(_app.Module("file")["read"]!)).before.Count).IsEqualTo(1);
        await Assert.That((await events.On(_app.Module("file")["save"]!)).before.Count).IsEqualTo(1);
        await Assert.That((await events.On(_app.Module("output")["write"]!)).before.Count).IsEqualTo(0);
    }

    // an item's event that isn't one (before/after fused into the name) can never bind: the build refuses it, naming
    // the events and the When
    [Test]
    [Arguments("%!app.type.step.on.after%")]
    [Arguments("%!app.type.step.on.before%")]
    public async Task APathNamingNoEvent_IsRefusedAtBuild_NamingTheEvents(string path)
    {
        var (handler, _) = await Make.Action(Ctx, "on", "event", ("Event", path), ("When", "before"),
            ("Action", Make.Call(Ctx, "Log"))).Bind(Ctx);

        var built = await ((global::app.module.IClass)handler!).Build();

        await built.IsFailure();
        await Assert.That(built.Error!.Key).IsEqualTo("EventNotFound");
        await Assert.That(built.Error.Message).Contains("start").And.Contains("When=before");
    }

    [Test]
    [Arguments("%!channel.audit.on.write%", "audit")]
    public async Task APathThatReachesNothingAtBuild_IsAWarning_NamingTheHop(string path, string hop)
    {
        var builder = new System.IO.MemoryStream();
        _app.actor.list.User.Channel.Register(new StreamChannel(_app.actor.list.User.Channel, "builder", builder, ChannelDirection.Output, ownsStream: false) { Mime = "text/plain" });
        var action = Make.Action(Ctx, "on", "event", ("Event", path), ("When", "before"), ("Action", Make.Call(Ctx, "Log")));
        var (handler, error) = await action.Bind(Ctx);
        await Assert.That(error).IsNull();

        var built = await ((global::app.module.IClass)handler!).Build();

        await built.IsSuccess();
        var written = System.Text.Encoding.UTF8.GetString(builder.ToArray());
        await Assert.That(written).Contains("reaches nothing at");
        await Assert.That(written).Contains(hop);
    }

    [Test]
    public async Task APathThatReachesAnEventAtBuild_WarnsNothing()
    {
        var builder = new System.IO.MemoryStream();
        _app.actor.list.User.Channel.Register(new StreamChannel(_app.actor.list.User.Channel, "builder", builder, ChannelDirection.Output, ownsStream: false) { Mime = "text/plain" });
        var (handler, _) = await Make.Action(Ctx, "on", "event", ("Event", "%!app.type.goal.on.start%"), ("When", "before"),
            ("Action", Make.Call(Ctx, "Log"))).Bind(Ctx);

        await (await ((global::app.module.IClass)handler!).Build()).IsSuccess();

        await Assert.That(builder.Length).IsEqualTo(0);
    }

    [Test]
    public async Task WhatIsNotAnEvent_IsTheError()
    {
        var bound = await On("%!app.type.goal%", "before", "Log");

        await bound.IsFailure();
        await Assert.That(bound.Error!.Key).IsEqualTo("EventNotFound");
        // a core item's events are the core's: click is a screen element's, not every item's
        await Assert.That(bound.Error.Message).Contains("this item's events are ask, create");
        await Assert.That(bound.Error.Message).DoesNotContain("click");
    }

    // at bind, what is missing is said: a name that is no event is the events' refusal; an item that isn't there is
    // the item unreached, never "names no event"
    [Test]
    public async Task AtBind_ANameThatIsNoEvent_IsRefusedNamingTheEvents()
    {
        var bound = await On("%!app.type.step.on.before%", "before", "Log");

        await bound.IsFailure();
        await Assert.That(bound.Error!.Key).IsEqualTo("EventNotFound");
        await Assert.That(bound.Error.Message).Contains("'before' names no event").And.Contains("When=before");
    }

    // the refusal's example is the path that was asked for, never another item's moment a writer would copy
    [Test]
    [Arguments("%!app.type.goal.on.before%", "app.type.goal")]
    [Arguments("%!app.type.action.on.after%", "app.type.action")]
    public async Task AtBind_TheRefusalNamesWhatWasAskedFor(string path, string asked)
    {
        var bound = await On(path, "before", "Log");

        await bound.IsFailure();
        await Assert.That(bound.Error!.Key).IsEqualTo("EventNotFound");
        await Assert.That(bound.Error.Message).Contains(asked);
        await Assert.That(bound.Error.Message).DoesNotContain("app.type.step");
    }

    [Test]
    public async Task AtBind_AnItemThatIsNotThere_IsUnreached()
    {
        var bound = await On("%!channel.audit.on.write%", "before", "Log");

        await bound.IsFailure();
        await Assert.That(bound.Error!.Key).IsEqualTo("EventUnreached");
        await Assert.That(bound.Error.Message).Contains("the item isn't there");
    }

    [Test]
    public async Task AWhenHoldingNothing_IsTheAnswer_NothingBound()
    {
        var bound = await On("%!app.type.goal.on.start%", "%unset%", "Log");

        await bound.IsFailure();
        await Assert.That(bound.Error!.Key).IsEqualTo("VariableNotFound");
        await Assert.That(_app.actor.list.User.@event.Bound()).IsEmpty();
    }

    [Test]
    public async Task AfterAGoal_TheCallRuns_WithItsArguments()
    {
        Goal("AfterCallback");
        Goal("MainGoal");
        await Bind("%!app.type.goal.on.start%", "after", "AfterCallback", ("callbackRan", true));

        await Make.Call(Ctx, "MainGoal").Start(Ctx);

        await Assert.That(await Value("callbackRan")).IsNotNull();
    }

    [Test]
    public async Task TheCall_ReadsTheItemItFiredFor_AndItsWritesStay_AndTheEventIsGoneAfter()
    {
        Goal("Watch", Keep("seen", "%!event!item%"));
        var target = Goal("Target");
        await Bind("%!app.goal[\"/Target\"].on.start%", "before", "Watch");

        await Make.Call(Ctx, "Target").Start(Ctx);

        await Assert.That(await Value("seen")).IsSameReferenceAs(target);
        await Assert.That(Ctx.call.Event).IsNull();
    }

    [Test]
    public async Task AfterAnAction_TheCallReadsItsResult()
    {
        Goal("Watch", Keep("seenResult", "%!event!data%"));
        await Bind("%!app.type.action.on.start%", "after", "Watch");

        var main = Goal("Main", Make.Step("set %x% = one", Make.Action(Ctx, "variable", "set", Make.Param(Ctx, "Name", "x", "variable"), ("Value", "one"))));
        await Make.Call(Ctx, "Main").Start(Ctx);

        await Assert.That((await Value("seenResult"))?.ToString()).IsEqualTo("one");
    }

    [Test]
    public async Task ANestedEventsCall_SeesItsOwnEvent_AndTheOuterCallItsOwnAgain()
    {
        // before Outer starts, Watch runs: it calls Inner (whose own before-start runs InnerWatch), then reads again
        Goal("InnerWatch", Keep("innerSeen", "%!event!item%"));
        var inner = Goal("Inner");
        Goal("Watch",
            Keep("outerBefore", "%!event!item%"),
            Make.Step("call Inner", Make.Call(Ctx, "Inner")),
            Keep("outerAfter", "%!event!item%"));
        var outer = Goal("Outer");
        await Bind("%!app.goal[\"/Outer\"].on.start%", "before", "Watch");
        await Bind("%!app.goal[\"/Inner\"].on.start%", "before", "InnerWatch");

        await Make.Call(Ctx, "Outer").Start(Ctx);

        await Assert.That(await Value("outerBefore")).IsSameReferenceAs(outer);
        await Assert.That(await Value("innerSeen")).IsSameReferenceAs(inner);
        await Assert.That(await Value("outerAfter")).IsSameReferenceAs(outer);
    }

    [Test]
    public async Task TwoParallelFirings_EachCallSeesItsOwnEvent()
    {
        // each handler waits between being handed its event and reading it — a shared slot would cross them
        var sleep = Make.Step("wait", Make.Action(Ctx, "timer", "sleep", ("Duration", "50ms")));
        Goal("WatchA", sleep, Keep("seenA", "%!event!item%"));
        Goal("WatchB", sleep, Keep("seenB", "%!event!item%"));
        var a = Goal("A");
        var b = Goal("B");
        await Bind("%!app.goal[\"/A\"].on.start%", "before", "WatchA");
        await Bind("%!app.goal[\"/B\"].on.start%", "before", "WatchB");

        await Task.WhenAll(Make.Call(Ctx, "A").Start(Ctx), Make.Call(Ctx, "B").Start(Ctx));

        await Assert.That(await Value("seenA")).IsSameReferenceAs(a);
        await Assert.That(await Value("seenB")).IsSameReferenceAs(b);
    }

    [Test]
    public async Task Unbind_TakesTheBindingOff()
    {
        var binding = await Bind("%!app.type.goal.on.start%", "before", "Log");

        var unbound = await new OnUnbind(Ctx)
        {
            Event = new global::app.data.@this<global::app.@event.@this>("Event", binding, context: Ctx),
        }.Start();

        await unbound.IsSuccess();
        await Assert.That(_app.actor.list.User.@event.Bound()).IsEmpty();
        await Assert.That((await _app.actor.list.User.@event.On(Goal("Some"))).before.Count).IsEqualTo(0);
    }

    [Test]
    public async Task ABinding_FiresOnlyWhileItsActorRuns()
    {
        Goal("Watch", Keep("seen", "%watched%"));
        Goal("Target");
        await Bind("%!app.goal[\"/Target\"].on.start%", "before", "Watch", ("watched", true));

        await Make.Call(Ctx, "Target").Start(_app.actor.list.System.Context);
        await Assert.That((await _app.actor.list.System.Context.Variable.Get("seen")).IsInitialized).IsFalse();

        // the same goal under the actor that bound it: it fires
        await Make.Call(Ctx, "Target").Start(Ctx);
        await Assert.That((await Ctx.Variable.Get("seen")).IsInitialized).IsTrue();
    }

    [Test]
    public async Task Cancel_AnswersItsValue_MarkedHandled()
    {
        var setting = await Ctx.call.Setting();
        await using var frame = Ctx.call.Push([], setting);
        frame.Event = new global::app.data.@this("!event", 1, context: Ctx);

        var cancelled = await new OnCancel(Ctx) { Value = new global::app.data.@this("", "override-value", context: Ctx) }.Start();

        await cancelled.IsSuccess();
        await Assert.That(cancelled.Handled).IsTrue();
        await Assert.That((await cancelled.Value())?.ToString()).IsEqualTo("override-value");
    }

    [Test]
    public async Task Cancel_WithNoValue_AnswersEmpty_MarkedHandled()
    {
        var setting = await Ctx.call.Setting();
        await using var frame = Ctx.call.Push([], setting);
        frame.Event = new global::app.data.@this("!event", 1, context: Ctx);

        var cancelled = await new OnCancel(Ctx).Start();

        await cancelled.IsSuccess();
        await Assert.That(cancelled.Handled).IsTrue();
    }

    // A bound call is the call as it was written, whole: the actor it names runs it, and one written to run on its own
    // does — the binding finds only the goal it names, and takes nothing else away.
    [Test]
    public async Task ABoundCall_KeepsItsActor_AndRunsOnItsOwn_AsItWasWritten()
    {
        // what Log saw is kept on the app, where a task's run writes as any run does
        Goal("Log",
            Make.Step("sleep 300ms", Make.Action(Ctx, "timer", "sleep", ("Duration", "300ms"))),
            Keep("!app.who", "%!app.actor.current.name%"));
        var run = Goal("Run", Keep("ran", "yes"));
        await (await Make.Action(Ctx, "on", "event", ("Event", "%!app.type.goal.on.start%"), ("When", "before"),
            ("Action", Make.Action(Ctx, "goal", "call", ("Name", "Log"), ("Actor", "system"), ("Parallel", true)))).Start(Ctx)).IsSuccess();

        await (await run.Start(Ctx)).IsSuccess();

        // on its own: the run went on without waiting for Log, which hasn't written yet
        await Assert.That(_app.property["who"]).IsNull();
        for (var waited = 0; _app.property["who"] == null && waited < 50; waited++) await Task.Delay(100);
        // as its actor: Log ran as the system actor
        await Assert.That((await _app.property["who"]!.Value())?.ToString()).IsEqualTo("System");
    }
}
