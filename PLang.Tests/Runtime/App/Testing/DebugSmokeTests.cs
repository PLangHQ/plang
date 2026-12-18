namespace PLang.Tests.App.Tester;

/// <summary>
/// Smoke guard for the Debug module's widened AfterAction/BeforeAction bindings.
/// The handlers were widened from (context) → (context, action, result) as part of the
/// Batch 6 payload-widening. Debug ignores the extra params (`(context, _, _) =>`) but
/// the dispatch path still pushes them — a mis-typed lambda signature would crash at
/// first fire. This test verifies Debug.Apply + Level="action" + one real action fires
/// all four handlers without throwing.
/// </summary>
public class DebugSmokeTests
{
    private global::app.@this _app = null!;
    private global::app.channel.type.stream.@this _capture = null!;

    [Before(Test)]
    public void Setup()
    {
        _app = global::PLang.Tests.Parent.App("/test").Testing();
        // Debug.Write routes via System.Channels.Get("debug") ?? Resolve("error").
        // Register a memory channel as "error" on System so debug output lands in a
        // capture buffer instead of the real stderr stream the channel was wired to.
        _app.actor.list.System.Channel.Register(global::app.channel.type.stream.@this.Memory(_app.actor.list.System.Channel,
            global::app.channel.list.@this.Error));
        _capture = (global::app.channel.type.stream.@this)
            (_app.actor.list.System.Channel.Get(global::app.channel.list.@this.Error))!;
    }

    [After(Test)]
    public async Task Teardown()
    {
        await _app.DisposeAsync();
    }

    private string ReadCapture()
    {
        // The MemoryStream has been written + flushed; rewind and read all.
        _capture.Stream.Position = 0;
        using var reader = new StreamReader(_capture.Stream, leaveOpen: true);
        return reader.ReadToEnd();
    }

    // A --debug grep that isn't a regex is refused, answered with its key — the run doesn't start on it.
    [Test]
    public async Task Debug_GrepThatIsNotARegex_IsAnsweredAsInvalidPattern()
    {
        _app.debug = new global::app.module.debug.@this(_app.type.list[typeof(global::app.module.debug.@this)]);
        await _app.actor.list.System.Setting.Flag("debug.setting", new Dictionary<string, object?> { ["grep"] = "a(b" }, _app.actor.list.System.Context);

        var grep = await _app.debug.Grep(_app.actor.list.System.Context);

        await Assert.That(grep.Error?.Key).IsEqualTo("InvalidPattern");
    }

    // The events a program lists are the ones bound: with a debugger, %!app.event.list% read before any step holds its
    // events, taken in at that ask.
    [Test]
    public async Task Debug_TheEventList_ReadBeforeAnyStep_HoldsTheDebuggersEvents()
    {
        _app.debug = new global::app.module.debug.@this(_app.type.list[typeof(global::app.module.debug.@this)]);
        var ctx = _app.actor.list.User.Context;

        var read = await new global::app.type.item.variable.parser.@this("%!app.event.list%", _app.type.list).Whole!.Start(ctx);

        await read.IsSuccess();
        var events = (await read.Value<global::app.type.item.list.@this>())!.Items(ctx).Select(each => each.Peek()).ToList();
        await Assert.That(events.OfType<global::app.@event.code.@this>().Count()).IsGreaterThan(0);
    }

    // A grep keeps only the lines it matches.
    [Test]
    public async Task Debug_Grep_KeepsTheLinesItMatches()
    {
        _app.debug = new global::app.module.debug.@this(_app.type.list[typeof(global::app.module.debug.@this)]);
        await _app.actor.list.System.Setting.Flag("debug.setting", new Dictionary<string, object?> { ["grep"] = "AFTER" }, _app.actor.list.System.Context);
        var ctx = _app.actor.list.User.Context;
        var goal = await RealGoalLoad.ViaChannel(_app, Make.Goal(ctx, "Dbg",
            Make.Step("set x", Make.Action(ctx, "variable", "set", Make.Param(ctx, "Name", "x", "variable"), ("Value", 1)))));
        _app.goal.list.Add(goal);

        await goal.Start(ctx);

        var debugOut = ReadCapture();
        await Assert.That(debugOut).Contains("DEBUG [AFTER]");
        await Assert.That(debugOut).DoesNotContain("DEBUG [BEFORE]");
    }

    // A watched variable set in a program's goal is shown; one set inside one of plang's own goals isn't (debug's watch is
    // a general event, which plang's own goals never run), unless the run's events reach every goal (event.setting.goal all).
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Debug_AWatchedSetInPlangsOwnGoal_IsShownOnlyWhenEventsReachEveryGoal(bool all)
    {
        _app.debug = new global::app.module.debug.@this(_app.type.list[typeof(global::app.module.debug.@this)]);
        await _app.actor.list.System.Setting.Flag("debug.setting", new Dictionary<string, object?> { ["variables"] = new List<object?> { "%trace%" } }, _app.actor.list.System.Context);
        if (all)
            await _app.actor.list.System.Setting.Flag("event.setting", new Dictionary<string, object?> { ["goal"] = "all" }, _app.actor.list.System.Context);
        var ctx = _app.actor.list.User.Context;
        var users = await RealGoalLoad.ViaChannel(_app, Make.Goal(ctx, "Mine",
            Make.Step("set trace", Make.Action(ctx, "variable", "set", Make.Param(ctx, "Name", "trace", "variable"), ("Value", "user")))));
        var plangs = await RealGoalLoad.ViaChannel(_app, Make.Goal(ctx, "Sys", "/system/Sys.goal",
            Make.Step("set trace", Make.Action(ctx, "variable", "set", Make.Param(ctx, "Name", "trace", "variable"), ("Value", "system")))));
        _app.goal.list.Add(users);
        _app.goal.list.Add(plangs);

        await users.Start(ctx);
        var afterUsers = ReadCapture();
        await plangs.Start(ctx);
        var afterPlangs = ReadCapture();

        await Assert.That(afterUsers).Contains("WATCH [trace] SET");
        await Assert.That(afterPlangs.Length > afterUsers.Length && afterPlangs[afterUsers.Length..].Contains("WATCH [trace] SET")).IsEqualTo(all);
    }

    // Debug config (level="action") set via the walk, then Activate() attaches BeforeAction +
    // AfterAction widened handlers. Running a goal with one action must fire them without throwing.
    [Test]
    public async Task Debug_LevelAction_AttachesWidenedHandlers_NoThrowOnFire()
    {
        // Fully-qualified: the `Debug` global alias is shadowed here by the sibling
        // PLang.Tests.App.Debug namespace (the App/Debug/ test folder). CLAUDE.md alias-clash trap.
        _app.debug = new global::app.module.debug.@this(_app.type.list[typeof(global::app.module.debug.@this)]);
        await _app.actor.list.System.Setting.Flag("debug.setting", new Dictionary<string, object?> { ["level"] = "action" }, _app.actor.list.System.Context);

        var goal = await RealGoalLoad.ViaChannel(_app, Make.Goal(_app.actor.list.User.Context, "Dbg",
            Make.Step("set x",
                Make.Action(_app.actor.list.User.Context, "variable", "set", Make.Param(_app.actor.list.User.Context, "Name", "x", "variable"), ("Value", 1)))));
        _app.goal.list.Add(goal);

        // If the widened lambda mis-handles the (action, result) params (e.g. dereferences a
        // null), this call throws. If signatures are correct, it completes and emits to stderr.
        await goal.Start(_app.actor.list.User.Context);

        var debugOut = ReadCapture();
        // Step-level markers come from the always-on handlers.
        await Assert.That(debugOut).Contains("DEBUG [BEFORE]");
        await Assert.That(debugOut).Contains("DEBUG [AFTER]");
        // Action-level markers come from the widened BeforeAction/AfterAction handlers —
        // their presence proves the widened lambdas ran without throwing.
        await Assert.That(debugOut).Contains("ACTION [BEFORE]");
        await Assert.That(debugOut).Contains("ACTION [AFTER]");
    }

    // A debug run shows each step's time, which debug takes itself: the step's frame is not timed, its Duration null,
    // while call timing isn't set.
    [Test]
    public async Task Debug_ShowsEachStepsTime_AndLeavesTheFrameUntimed()
    {
        _app.debug = new global::app.module.debug.@this(_app.type.list[typeof(global::app.module.debug.@this)]);
        var ctx = _app.actor.list.User.Context;
        var durations = new List<object?>();
        await _app.actor.list.User.@event.Add(new global::app.@event.code.@this(_app.type.list["step"], "start", global::app.@event.When.after,
            (_, result, context) => { durations.Add(context.call.Current?.Duration); return Task.FromResult(result); },
            _app.actor.list.User, global::app.@event.code.@this.Always));
        var goal = await RealGoalLoad.ViaChannel(_app, Make.Goal(ctx, "Dbg",
            Make.Step("set x", Make.Action(ctx, "variable", "set", Make.Param(ctx, "Name", "x", "variable"), ("Value", 1)))));
        _app.goal.list.Add(goal);

        await goal.Start(ctx);

        await Assert.That(ReadCapture()).Matches(@"DEBUG \[AFTER\]: Step .* \([0-9.]+ ms\)");
        await Assert.That(durations).IsNotEmpty();
        await Assert.That(durations.All(duration => duration is null)).IsTrue();
    }

    // the step's variables are listed as the step reads them: a shortcut (%!error%, in a recovery) is no variable in
    // memory, and is still shown, never "(undefined)"
    [Test]
    public async Task Debug_AShortcutTheStepReads_IsListedAsTheStepReadsIt()
    {
        _app.debug = new global::app.module.debug.@this(_app.type.list[typeof(global::app.module.debug.@this)]);
        await _app.actor.list.System.Setting.Flag("debug.setting", new Dictionary<string, object?> { ["level"] = "action" }, _app.actor.list.System.Context);
        var ctx = _app.actor.list.User.Context;
        var show = await RealGoalLoad.ViaChannel(_app, Make.Goal(ctx, "Show",
            Make.Step("set seen", Make.Action(ctx, "variable", "set", Make.Param(ctx, "Name", "seen", "variable"), ("Value", "%!error.Message%")))));
        _app.goal.list.Add(show);
        var failing = new global::app.goal.step.@this(_app.type.list) { Text = "fail" };
        var read = await new global::app.goal.step.action.formal.Reader(failing, _app.module)
            .Read("error.throw(Message=\"it broke\", Key=\"Broke\"); on.error(Recovery=[goal.call(Name=\"Show\")])", ctx);
        var line = (global::app.goal.step.action.list.@this)read.Peek()!;
        var goal = await RealGoalLoad.ViaChannel(_app, Make.Goal(ctx, "Dbg", Make.Step("fail", line.Items().ToArray())));
        _app.goal.list.Add(goal);

        await goal.Start(ctx);

        var debugOut = ReadCapture();
        await Assert.That((await (await ctx.Variable.Get("seen")).Value())?.ToString()).IsEqualTo("it broke");
        await Assert.That(debugOut).Contains("%!error% = ");
        await Assert.That(debugOut).DoesNotContain("%!error% = (undefined)");
    }

    // --debug.setting={"llm":{"user":true,"response":true}} shows each step's variables: a step that reads the app (the
    // builder's `build.load, write to %app%`) shows it, and the run completes — the app is held in the very memory
    // the view lists, and is never walked back into.
    [Test]
    public async Task Debug_LlmView_AStepHoldingTheApp_IsShown()
    {
        _app.debug = new global::app.module.debug.@this(_app.type.list[typeof(global::app.module.debug.@this)]);
        await _app.actor.list.System.Setting.Flag("debug.setting", new Dictionary<string, object?>
        {
            ["llm"] = new Dictionary<string, object?> { ["user"] = true, ["response"] = true },
        }, _app.actor.list.System.Context);
        var ctx = _app.actor.list.User.Context;
        var goal = await RealGoalLoad.ViaChannel(_app, Make.Goal(ctx, "Dbg",
            Make.Step("set app", Make.Action(ctx, "variable", "set", Make.Param(ctx, "Name", "app", "variable"), ("Value", "%!app%"))),
            Make.Step("set copy", Make.Action(ctx, "variable", "set", Make.Param(ctx, "Name", "copy", "variable"), ("Value", "%app%")))));
        _app.goal.list.Add(goal);

        var run = await goal.Start(ctx);

        await run.IsSuccess();
        var debugOut = ReadCapture();
        await Assert.That(debugOut).Contains("%app% = ");
        await Assert.That(debugOut).DoesNotContain("cannot be shown");
    }

    // --debug.setting={"variables":["trace"]} binds through the setting walk as a list of names.
    [Test]
    public async Task Debug_Variables_BindAsNames()
    {
        _app.debug = new global::app.module.debug.@this(_app.type.list[typeof(global::app.module.debug.@this)]);
        var set = await _app.actor.list.System.Setting.Flag("debug.setting", new Dictionary<string, object?> { ["variables"] = new List<object?> { "trace", "%goal%" } }, _app.actor.list.System.Context);

        await set.IsSuccess();
        await Assert.That((await _app.actor.list.System.Context.Setting.Get<global::app.module.debug.setting.@this>()).Variables.Items(_app.actor.list.System.Context).Select(v => v.Peek()?.ToString()).ToList())
            .IsEquivalentTo(new List<string> { "trace", "%goal%" });
    }

    // A watched variable logs its create, change and delete through the store's own events; an
    // unwatched one logs nothing.
    [Test]
    public async Task Debug_WatchedVariable_LogsSetAndDeleted()
    {
        _app.debug = new global::app.module.debug.@this(_app.type.list[typeof(global::app.module.debug.@this)]);
        await _app.actor.list.System.Setting.Flag("debug.setting", new Dictionary<string, object?> { ["variables"] = new List<object?> { "%trace%" } }, _app.actor.list.System.Context);
        var store = _app.actor.list.User.Context.Variable;

        await store.Set("trace", 1);
        await store.Set("trace", "now text");
        await store.Remove("trace");
        await store.Set("other", 1);

        var debugOut = ReadCapture();
        await Assert.That(debugOut).Contains("WATCH [trace] SET");
        await Assert.That(debugOut).Contains("Type: number");
        await Assert.That(debugOut).Contains("Type: text");
        await Assert.That(debugOut).Contains("WATCH [trace] DELETED");
        await Assert.That(debugOut).DoesNotContain("WATCH [other]");
    }
}
