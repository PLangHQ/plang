using Make = global::PLang.Tests.Shared.Make;

namespace PLang.Tests.App.Goals;

/// <summary>
/// `call X in parallel` (goal.call Parallel): the call answers a task and the step goes on; the task is listed under the
/// actor that runs it while it runs, and leaves the list when it ends. Its result is reached through Wait; a failure
/// nobody waited for goes to the actor's error channel, and a later Wait still answers it. What ran before what is read
/// from what the goals wrote, never from durations.
/// </summary>
public class TaskTests
{
    private global::app.@this _app = null!;
    private System.IO.MemoryStream _errors = null!;

    [Before(Test)]
    public void Setup()
    {
        _app = global::PLang.Tests.Parent.App("/tmp/task-" + System.Guid.NewGuid().ToString("N")[..8]).Testing();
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

    private global::app.goal.step.action.@this Sleep(int ms) => Make.Action(Ctx, "timer", "sleep", ("Duration", $"{ms}ms"));

    private global::app.goal.step.action.@this InParallel(string goal, params (string name, object? value)[] more)
        => Make.Action(Ctx, "goal", "call", new[] { ("Name", (object?)goal), ("Parallel", (object?)true) }.Concat(more).ToArray());

    // Caller: call <goal> in parallel, write to %task% — and the task it answered
    private async Task<global::app.task.@this> Started(string goal, params (string name, object? value)[] more)
    {
        var caller = await Load("Caller", Make.Step($"call {goal} in parallel, write to %task%", InParallel(goal, more), Set("task", "%!data%")));
        await (await caller.Start(Ctx)).IsSuccess();
        return (global::app.task.@this)(await Ctx.Variable.Get("task")).Peek()!;
    }

    private string Errors => System.Text.Encoding.UTF8.GetString(_errors.ToArray());

    // a condition met within a few seconds
    private static async Task<bool> Soon(System.Func<bool> met)
    {
        for (var i = 0; i < 100; i++) { if (met()) return true; await Task.Delay(50); }
        return false;
    }

    // The run ends when its tasks do: a run whose goal starts a task and returns comes back only after the task ended.
    [Test]
    public async Task TheRun_EndsWhenItsTasksDo()
    {
        var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "run-tasks-" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(root, ".build"));
        try
        {
            // its session open (stores in memory), its testing then turned off: the app runs its goal, not the test runner
            await using var app = global::PLang.Tests.Parent.App(root).Testing();
            app.test!.Enabled = false;
            var ctx = app.actor.list.User.Context;
            app.goal.list.Add(Make.Goal(ctx, "Slow", "/Slow.goal", Make.Step("sleep", Make.Action(ctx, "timer", "sleep", ("Duration", "300ms")))));
            var start = Make.Goal(ctx, "Start", "/Start.goal", Make.Step("call Slow in parallel",
                Make.Action(ctx, "goal", "call", ("Name", "Slow"), ("Parallel", true))));
            System.IO.File.WriteAllText(System.IO.Path.Combine(root, "Start.goal"), "Start\n- call Slow in parallel\n");
            System.IO.File.WriteAllText(System.IO.Path.Combine(root, ".build", "start.pr"), await ctx.Pr(start));
            var clock = System.Diagnostics.Stopwatch.StartNew();

            await (await app.Start()).IsSuccess();

            await Assert.That(app.actor.list.User.Task.list.Any()).IsFalse();
            await Assert.That(clock.ElapsedMilliseconds).IsGreaterThanOrEqualTo(285);
        }
        finally { System.IO.Directory.Delete(root, true); }
    }

    // A run's end waits without asking: a task that fails after its goal returned still reports itself
    [Test]
    public async Task WaitingAtTheEnd_LeavesALateFailureReported()
    {
        await Load("Fails", Make.Step("sleep", Sleep(200)),
            Make.Step("throw", Make.Action(Ctx, "error", "throw", ("Message", "late and broken"), ("Key", "LateBroke"))));
        await Started("Fails");

        await _app.actor.list.User.Task.Wait();

        await Assert.That(await Soon(() => Errors.Contains("late and broken"))).IsTrue();
    }

    // A task a task starts is waited for too
    [Test]
    public async Task WaitingAtTheEnd_WaitsForATaskATaskStarted()
    {
        await Load("Inner", Make.Step("sleep", Sleep(300)));
        await Load("Outer", Make.Step("call Inner in parallel", InParallel("Inner")));
        await Started("Outer");

        await _app.actor.list.User.Task.Wait();

        await Assert.That(_app.actor.list.User.Task.list.Any()).IsFalse();
    }

    // A task reads its caller's null, and what it adds starts a list of its own: the caller's stays null
    [Test]
    public async Task AnAddToACallersNull_StartsTheTasksOwnList()
    {
        await Load("Fill", Make.Step("add apple to cart", Make.Action(Ctx, "list", "add",
                Make.Param(Ctx, "ListName", "cart", "variable"), ("Value", "apple"))),
            Make.Step("return cart", Return("%cart%")));
        await Ctx.Variable.Set("cart", null);

        var done = await (await Started("Fill")).Wait();

        await done.IsSuccess();
        await Assert.That(((global::app.type.item.list.@this)await done.Value()).Count).IsEqualTo(1);
        await Assert.That((await Ctx.Variable.Get("cart")).Peek().IsNull).IsTrue();
    }

    // A call's parameters are settled when it is made, in the caller — a call in parallel too: two in a row, the
    // caller's variable changed between them, each gets what it was given, never what the variable holds by the time
    // its task runs
    [Test]
    public async Task TwoParallelCallsInARow_EachGetsItsOwnParameters()
    {
        await Load("Echo", Make.Step("return name", Return("%name%")));
        (string, object?) Named(string variable) => ("Parameter", new List<object?> { Make.Built(Ctx, "name", $"%{variable}%") });
        var caller = await Load("Caller",
            Make.Step("set which to first", Set("which", "first")),
            Make.Step("call Echo name=%which% in parallel, write to %one%", InParallel("Echo", Named("which")), Set("one", "%!data%")),
            Make.Step("set which to second", Set("which", "second")),
            Make.Step("call Echo name=%which% in parallel, write to %two%", InParallel("Echo", Named("which")), Set("two", "%!data%")));

        await (await caller.Start(Ctx)).IsSuccess();

        var one = (global::app.task.@this)(await Ctx.Variable.Get("one")).Peek()!;
        var two = (global::app.task.@this)(await Ctx.Variable.Get("two")).Peek()!;
        await Assert.That((await (await one.Wait()).Value())?.ToString()).IsEqualTo("first");
        await Assert.That((await (await two.Wait()).Value())?.ToString()).IsEqualTo("second");
    }

    // PlangOS's Claude box: Say calls Turn content=%content% in parallel; Turn calls the parent's goal with
    // message=%content% — the argument goes up as the json of what %content% holds (it failed: "CurrentDepth (1000)")
    [Test]
    public async Task AParallelCallsParameter_GoesUpToTheParent_AsWhatItHolds()
    {
        string? sent = null;
        System.IO.Directory.CreateDirectory(_app.filesystem.root.Absolute);
        System.IO.File.WriteAllText(System.IO.Path.Combine(_app.filesystem.root.Absolute, "agent.md"), "Answer in json.");
        System.IO.File.WriteAllText(System.IO.Path.Combine(_app.filesystem.root.Absolute, "instructions.md"), "{% if window == 0 %}be brief{% endif %}");
        _app.parent.Link = json =>
        {
            sent = json;
            var id = System.Text.Json.JsonDocument.Parse(json).RootElement.GetProperty("call").GetProperty("id").GetString();
            _app.parent.Answered(System.Text.Json.JsonDocument.Parse("{\"id\":\"" + id + "\",\"result\":\"ok\"}").RootElement);
            return Task.CompletedTask;
        };
        await Load("Turn", Make.Step("call the parent's Claude with message=%content%, write to %reply%",
            Make.Action(Ctx, "goal", "call", ("Name", "%!app.parent.goal[\"Claude\"]%"),
                ("Parameter", new List<object?> { Make.Built(Ctx, "message", "%content%") })),
            Set("reply", "%!data%")));
        var caller = await Load("Say",
            // as the shell makes its instructions: a template rendered with the window's numbers
            Make.Step("render the instructions", Make.Action(Ctx, "ui", "render", ("Template", "/instructions.md"), ("IsFile", true),
                    ("Parameter", new List<object?> { Make.Built(Ctx, "window", "0") })),
                Make.Action(Ctx, "variable", "set", Make.Param(Ctx, "Name", "instructions", "variable"), ("Value", "%!data%"))),
            // as the shell reads its standard: a file read, set as text
            Make.Step("read the standard", Make.Action(Ctx, "file", "read", ("Path", "/agent.md")),
                Make.Action(Ctx, "variable", "set", Make.Param(Ctx, "Name", "standard", "variable"), ("Value", "%!data%"), ("Type", "text"))),
            Make.Step("set asked", Set("asked", new Dictionary<string, object?> { ["say"] = "hello" })),
            // as the shell makes it: a list whose text is a template of other variables
            Make.Step("set content", Set("content", new List<object?> { new Dictionary<string, object?> { ["type"] = "text", ["text"] = "%instructions%\n\n%standard%\n\n---\n\n%asked.say%" } })),
            Make.Step("call Turn content=%content% in parallel, write to %turn%",
                InParallel("Turn", ("Parameter", new List<object?> { Make.Built(Ctx, "content", "%content%") })), Set("turn", "%!data%")));

        await (await caller.Start(Ctx)).IsSuccess();
        var turn = (global::app.task.@this)(await Ctx.Variable.Get("turn")).Peek()!;
        var done = await turn.Wait();

        await Assert.That(done.Success).IsTrue().Because(done.Error?.Message ?? "");
        await Assert.That(sent).Contains("Answer in json.\\n\\n---\\n\\nhello");
    }

    // the parent answers each call that goes up with "ok", keeping the message
    private System.Func<List<string>> Parented()
    {
        var sent = new List<string>();
        _app.parent.Link = json =>
        {
            lock (sent) sent.Add(json);
            var id = System.Text.Json.JsonDocument.Parse(json).RootElement.GetProperty("call").GetProperty("id").GetString();
            _app.parent.Answered(System.Text.Json.JsonDocument.Parse("{\"id\":\"" + id + "\",\"result\":\"ok\"}").RootElement);
            return Task.CompletedTask;
        };
        return () => sent;
    }

    // a parent goal's call sends the parameters its call gives it, by name, up the link
    [Test]
    public async Task AParentGoalsCall_SendsItsParametersUp()
    {
        var sent = Parented();
        var ask = await Load("Ask", Make.Step("call the parent's Claude with message=\"hi\", count=2",
            Make.Action(Ctx, "goal", "call", ("Name", "%!app.parent.goal[\"Claude\"]%"),
                ("Parameter", new List<object?> { Make.Built(Ctx, "message", "hi"), Make.Built(Ctx, "count", "2") }))));

        await (await ask.Start(Ctx)).IsSuccess();

        var call = System.Text.Json.JsonDocument.Parse(sent().Single()).RootElement.GetProperty("call");
        await Assert.That(call.GetProperty("goal").GetString()).IsEqualTo("Claude");
        await Assert.That(call.GetProperty("parameters").GetProperty("message").GetString()).IsEqualTo("hi");
        await Assert.That(call.GetProperty("parameters").GetProperty("count").ToString()).IsEqualTo("2");
    }

    // a parent goal is the parent's: the caller's "before each goal" doesn't run for it; the goal.call that makes it is
    // the caller's, and what is bound after it runs
    [Test]
    public async Task AParentGoal_RunsNoneOfTheCallersGoalEvents_ItsGoalCallStillRunsThem()
    {
        Parented();
        var goals = new List<string>();
        var calls = new List<string>();
        var user = _app.actor.list.User;
        await user.@event.Add(new global::app.@event.code.@this(_app.type.list["goal"], "start", global::app.@event.When.before,
            (item, result, _) => { lock (goals) goals.Add(((global::app.goal.@this)item).Name); return Task.FromResult(result); },
            user, global::app.@event.code.@this.Always));
        await user.@event.Add(new global::app.@event.code.@this(_app.Module("goal")["call"]!, "start", global::app.@event.When.after,
            (item, result, _) => { lock (calls) calls.Add("goal.call"); return Task.FromResult(result); },
            user, global::app.@event.code.@this.Always));
        var ask = await Load("Ask", Make.Step("call the parent's Claude",
            Make.Action(Ctx, "goal", "call", ("Name", "%!app.parent.goal[\"Claude\"]%"))));

        await (await ask.Start(Ctx)).IsSuccess();

        await Assert.That(goals).IsEquivalentTo(new[] { "Ask" });
        await Assert.That(calls).IsEquivalentTo(new[] { "goal.call" });
    }

    // a .pr built when return counted its goals in Depth: the 1 it froze for a plain return ends the step's own goal alone,
    // as built, and one the step wrote is refused, since it counted otherwise
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AReturnBuiltWithDepth_EndsItsOwnGoal_OrIsRefused(bool written)
    {
        var plain = Make.Action(Ctx, "goal", "return", written ? [("Depth", 2L)] : []);
        if (!written) plain.Default.Add(new global::app.type.property.@this
            { Name = "depth", Type = Ctx.App.type.list["number"], Value = (global::app.type.item.number.@this)1 });
        await Load("C", Make.Step("return", plain), Make.Step("set %c% = after", Set("c", "after")));
        await Load("B", Make.Step("call C", Make.Action(Ctx, "goal", "call", ("Name", "C"))),
            Make.Step("set %b% = after", Set("b", "after")));
        var a = await Load("A", Make.Step("call B", Make.Action(Ctx, "goal", "call", ("Name", "B"))));

        var answer = await a.Start(Ctx);

        await Assert.That(answer.Error?.Key).IsEqualTo(written ? "UnknownProperty" : null);
        await Assert.That((await Ctx.Variable.Get("c")).IsInitialized).IsFalse();
        await Assert.That((await Ctx.Variable.Get("b")).IsInitialized).IsEqualTo(!written);
    }

    // a return one level up from C ends C and B; A goes on with the value
    [Test]
    public async Task AReturnOneLevelUp_EndsItsGoalAndItsCaller_TheNextGoesOnWithTheValue()
    {
        await Load("C", Make.Step("return false, 1 level up", Make.Action(Ctx, "goal", "return", ("Data", false), ("Level", 1L))),
            Make.Step("set %c% = after", Set("c", "after")));
        await Load("B", Make.Step("call C", Make.Action(Ctx, "goal", "call", ("Name", "C"))),
            Make.Step("set %b% = after", Set("b", "after")));
        var a = await Load("A", Make.Step("call B, write to %got%", Make.Action(Ctx, "goal", "call", ("Name", "B")), Set("got", "%!data%")),
            Make.Step("set %a% = after", Set("a", "after")));

        await (await a.Start(Ctx)).IsSuccess();

        await Assert.That((await Ctx.Variable.Get("c")).IsInitialized).IsFalse();
        await Assert.That((await Ctx.Variable.Get("b")).IsInitialized).IsFalse();
        await Assert.That((await Ctx.Variable.GetValue("a"))?.ToString()).IsEqualTo("after");
        await Assert.That((await Ctx.Variable.GetValue("got"))?.ToString()).IsEqualTo("False");
    }

    // The run's cancellation cancels its actors: the wait ends, the task Cancelled and never reported
    [Test]
    public async Task CancellingTheActor_EndsTheWait_TheTaskCancelled_NotReported()
    {
        // a sleep far longer than the bound: a wait under the bound ended because it was cancelled, never because the
        // sleep ran out, however loaded the machine
        await Load("Slow", Make.Step("sleep", Sleep(60_000)));
        var task = await Started("Slow");
        var clock = System.Diagnostics.Stopwatch.StartNew();

        _app.actor.list.User.Cancel();
        await _app.actor.list.User.Task.Wait();

        await Assert.That(clock.ElapsedMilliseconds).IsLessThan(30_000);
        var waited = await task.Wait();
        await Assert.That(waited.Error!.Key).IsEqualTo("Cancelled");
        await Assert.That(Errors).DoesNotContain("Cancelled");
    }

    [Test]
    public async Task AParallelCall_AnswersATask_AndTheNextStepRunsBeforeTheGoalEnds()
    {
        await Load("Slow", Make.Step("sleep", Sleep(1000)), Make.Step("append task", Set("order", "%order%,task")),
            Make.Step("return order", Return("%order%")));
        var caller = await Load("Caller",
            Make.Step("call Slow in parallel, write to %task%", InParallel("Slow"), Set("task", "%!data%")),
            Make.Step("set order", Set("order", "caller")));

        await (await caller.Start(Ctx)).IsSuccess();
        var task = (await Ctx.Variable.Get("task")).Peek() as global::app.task.@this;
        await Assert.That(task).IsNotNull();
        var waited = await task!.Wait();

        // the step after the call ran before the task read %order% (its reads fall through to the caller's, live);
        // what the task wrote stays in it
        await Assert.That((await waited.Value())?.ToString()).IsEqualTo("caller,task");
        await Assert.That((await (await Ctx.Variable.Get("order")).Value())?.ToString()).IsEqualTo("caller");
    }

    private global::app.goal.step.action.@this Return(string value) => Make.Action(Ctx, "goal", "return", ("Data", value));

    // a task's writes stay in it — a member written into a value it read from its caller included; two tasks writing one
    // name never overwrite each other
    [Test]
    public async Task ATasksWrites_StayInIt_AndSiblingsNeverOverwriteEachOther()
    {
        await Ctx.Variable.Set("kept", new Dictionary<string, object?> { ["order"] = "caller" });
        await Load("A", Make.Step("set v", Set("v", "a")), Make.Step("set kept mark", Set("%kept.mark%", "a")),
            Make.Step("sleep", Sleep(500)), Make.Step("return v", Return("%v%")));
        await Load("B", Make.Step("set v", Set("v", "b")), Make.Step("return v", Return("%v%")));
        var a = await Started("A");
        var b = await Started("B");

        await Assert.That((await (await a.Wait()).Value())?.ToString()).IsEqualTo("a");
        await Assert.That((await (await b.Wait()).Value())?.ToString()).IsEqualTo("b");
        await Assert.That((await Ctx.Variable.Get("v")).IsInitialized).IsFalse();
        var kept = await Ctx.Variable.Get("kept");
        await Assert.That((await ((global::app.type.item.@this)(await kept.Value())!).Get(kept, "mark")).IsInitialized).IsFalse();
    }

    [Test]
    public async Task APlainCall_AnswersTheGoalsResult_AndStartsNoTask()
    {
        await Load("Callee", Make.Step("return done", Make.Action(Ctx, "goal", "return", ("Data", "done"))));
        var caller = await Load("Caller", Make.Step("call Callee, write to %got%", Make.Call(Ctx, "Callee"), Set("got", "%!data%")));

        await (await caller.Start(Ctx)).IsSuccess();

        await Assert.That((await (await Ctx.Variable.Get("got")).Value())?.ToString()).IsEqualTo("done");
        await Assert.That(_app.actor.list.User.Task.list.Count()).IsEqualTo(0);
    }

    [Test]
    public async Task ARunningTask_IsListedUnderItsActor_AndLeavesWhenItEnds_ItsVariableStillHoldingIt()
    {
        await Load("Slow", Make.Step("sleep", Sleep(1000)));
        var task = await Started("Slow");

        await Assert.That(_app.actor.list.User.Task.list).Contains(task);
        var byId = await _app.actor.list.User.Task.Get(Ctx.Ok(_app.actor.list.User.Task), task.Id.ToString()!);
        await Assert.That(byId.Peek()).IsSameReferenceAs(task);
        await Assert.That(task.Ended.Value).IsFalse();

        await task.Wait();

        await Assert.That(_app.actor.list.User.Task.list).DoesNotContain(task);
        await Assert.That(task.Ended.Value).IsTrue();
        await Assert.That((await Ctx.Variable.Get("task")).Peek()).IsSameReferenceAs(task);
    }

    [Test]
    public async Task AFailureNobodyWaitedFor_GoesToTheErrorChannel_AndALaterWaitStillAnswersIt()
    {
        await Load("Fails", Make.Step("throw", Make.Action(Ctx, "error", "throw", ("Message", "the background broke"), ("Key", "BackgroundBroke"))));
        var task = await Started("Fails");

        await Assert.That(await Soon(() => Errors.Contains("the background broke"))).IsTrue();

        var waited = await task.Wait();
        await waited.IsFailure();
        await Assert.That(waited.Error!.Key).IsEqualTo("BackgroundBroke");
    }

    [Test]
    public async Task AFailureWaitedFor_IsTheWaitsAnswer_AndIsNotReported()
    {
        await Load("Fails", Make.Step("sleep", Sleep(1000)),
            Make.Step("throw", Make.Action(Ctx, "error", "throw", ("Message", "the waited one broke"), ("Key", "WaitedBroke"))));
        var task = await Started("Fails");

        var waited = await task.Wait();

        await waited.IsFailure();
        await Assert.That(waited.Error!.Key).IsEqualTo("WaitedBroke");
        await Assert.That(Errors).DoesNotContain("the waited one broke");
    }

    [Test]
    public async Task TheActorNamed_RunsIt_AndListsIt()
    {
        await Load("Mark", Make.Step("sleep", Sleep(1000)), Make.Step("return actor", Return("%!context.Actor.Name%")));
        var task = await Started("Mark", ("Actor", "system"));

        await Assert.That(_app.actor.list.System.Task.list).Contains(task);
        await Assert.That(_app.actor.list.User.Task.list).DoesNotContain(task);

        await Assert.That((await (await task.Wait()).Value())?.ToString()).IsEqualTo("System");
    }

    private global::app.goal.step.action.@this Add(string list, string value)
        => Make.Action(Ctx, "list", "add", Make.Param(Ctx, "ListName", list, "variable"), ("Value", value));

    private async Task<List<string?>> Texts(global::app.data.@this held)
    {
        var rows = new List<string?>();
        foreach (var row in ((global::app.type.item.list.@this)(await held.Value())!).Items(Ctx)) rows.Add((await row.Value())?.ToString());
        return rows;
    }

    // a list a task read from its caller and added to is the task's own copy: the caller's is as it was
    [Test]
    public async Task AnAddInATask_ToItsCallersList_LeavesTheCallersAsItWas()
    {
        await Ctx.Variable.Set("items", new List<object?> { "a" });
        await Load("Adds", Make.Step("add x", Add("items", "x")), Make.Step("return items", Return("%items%")));

        var task = await Started("Adds");
        var waited = await task.Wait();

        await Assert.That(await Texts(waited)).IsEquivalentTo(new[] { "a", "x" });
        await Assert.That(await Texts(await Ctx.Variable.Get("items"))).IsEquivalentTo(new[] { "a" });
    }

    // a plain call inside a task runs in the task's context: what the called goal writes stays in the task, and the
    // task's next step reads it
    [Test]
    public async Task APlainCallInsideATask_RunsInTheTask_ItsWritesStayThere()
    {
        await Load("Writes", Make.Step("set w", Set("w", "x")));
        await Load("Calls", Make.Step("call Writes", Make.Call(Ctx, "Writes")), Make.Step("return w", Return("%w%")));

        var waited = await (await Started("Calls")).Wait();

        await Assert.That((await waited.Value())?.ToString()).IsEqualTo("x");
        await Assert.That((await Ctx.Variable.Get("w")).IsInitialized).IsFalse();
    }

    // a task setting a name its caller's frame keeps (the caller's parameter) writes its own: the caller's is unchanged
    [Test]
    public async Task ATaskSettingANameItsCallersFrameKeeps_LeavesTheCallersValue()
    {
        await Load("SetsCity", Make.Step("set city", Set("city", "task's")), Make.Step("return city", Return("%city%")));
        await Load("Caller", Make.Step("call SetsCity in parallel, write to %task%", InParallel("SetsCity"), Set("task", "%!data%")),
            Make.Step("wait for it", Make.Action(Ctx, "task", "wait", ("Task", "%task%"))),
            Make.Step("return city", Return("%city%")));
        var outer = await Load("Outer", Make.Step("call Caller city=caller's, write to %got%",
            Make.Call(Ctx, "Caller", ("city", "caller's")), Set("got", "%!data%")));

        await (await outer.Start(Ctx)).IsSuccess();

        await Assert.That((await (await Ctx.Variable.Get("got")).Value())?.ToString()).IsEqualTo("caller's");
    }

    // a typed list copies as itself: the task's copy is a list<text>, the caller's untouched
    [Test]
    public async Task AnAddInATask_ToItsCallersTypedList_CopiesItAsATypedList()
    {
        await Ctx.Variable.Set("items", new global::app.type.item.list.@this<global::app.type.item.text.@this>(
            new global::app.type.item.@this[] { Ctx.Text("a") },
            _app.type.list[typeof(global::app.type.item.list.@this<global::app.type.item.text.@this>)]));
        await Load("Adds", Make.Step("add x", Add("items", "x")), Make.Step("return items", Return("%items%")));

        var waited = await (await Started("Adds")).Wait();

        await Assert.That(waited.Peek()).IsTypeOf<global::app.type.item.list.@this<global::app.type.item.text.@this>>();
        await Assert.That(await Texts(waited)).IsEquivalentTo(new[] { "a", "x" });
        await Assert.That(await Texts(await Ctx.Variable.Get("items"))).IsEquivalentTo(new[] { "a" });
    }

    [Test]
    public async Task TwoSiblingsAddingToTheirCallersList_NeverSeeEachOthersAdditions()
    {
        await Ctx.Variable.Set("items", new List<object?> { "a" });
        await Load("AddsB", Make.Step("add b", Add("items", "b")), Make.Step("sleep", Sleep(300)), Make.Step("return items", Return("%items%")));
        await Load("AddsC", Make.Step("add c", Add("items", "c")), Make.Step("sleep", Sleep(300)), Make.Step("return items", Return("%items%")));

        var b = await Started("AddsB");
        var c = await Started("AddsC");

        await Assert.That(await Texts(await b.Wait())).IsEquivalentTo(new[] { "a", "b" });
        await Assert.That(await Texts(await c.Wait())).IsEquivalentTo(new[] { "a", "c" });
        await Assert.That(await Texts(await Ctx.Variable.Get("items"))).IsEquivalentTo(new[] { "a" });
    }

    // A deadline is its own flow's: a timeout in one task never cancels a sibling running beside it on the same actor.
    [Test]
    public async Task ATimeoutInOneTask_DoesNotCancelItsSibling()
    {
        // TimesOut can't end on its own: its deadline is the only way out. The sibling's sleep reads its own token, which
        // nothing cancels, so it always ends "done". Load slows this, never flips it. (That the two never share a token
        // is the next pin: each runs in a context of its own.)
        await Load("TimesOut", Make.Step("sleep, timeout after 1000ms", Sleep(60_000),
            Make.Action(Ctx, "on", "timeout", ("After", System.TimeSpan.FromMilliseconds(1000)))));
        await Load("Sibling", Make.Step("sleep", Sleep(2000)), Make.Step("return done", Return("done")));

        var timesOut = await Started("TimesOut");
        var sibling = await Started("Sibling");

        await Assert.That((await timesOut.Wait()).Error?.Key).IsEqualTo("Timeout");
        await Assert.That((await (await sibling.Wait()).Value())?.ToString()).IsEqualTo("done");
    }

    // each task runs in a context of its own — not its caller's, not its sibling's: its memory, its cancellation (a
    // deadline one pushes is never another's)
    [Test]
    public async Task TwoTasks_EachRunInAContextOfItsOwn()
    {
        await Load("Where", Make.Step("return the context", Return("%!context.Id%")));

        var first = await (await Started("Where")).Wait();
        var second = await (await Started("Where")).Wait();

        var ids = new[] { Ctx.Id, (await first.Value())?.ToString(), (await second.Value())?.ToString() };
        await Assert.That(ids.Distinct().Count()).IsEqualTo(3);
    }

    private async Task<global::app.data.@this> Action(string module, string action, params (string name, object? value)[] properties)
        => await Make.Action(Ctx, module, action, properties).Start(Ctx);

    [Test]
    public async Task Cancel_StopsTheGoal_AnswersNothing_AndALaterWaitFailsCancelled_NeverReported()
    {
        // held open until the cancel releases it: a busy machine can't let it end first
        await Load("Slow", Make.Step("sleep", Sleep(60_000)), Make.Step("set after", Set("after", 1)));
        await Started("Slow");

        var cancelled = await Action("task", "cancel", ("Task", "%task%"));

        await cancelled.IsSuccess();
        await Assert.That(cancelled.Peek().IsNull).IsTrue();
        var waited = await Action("task", "wait", ("Task", "%task%"));
        await Assert.That(waited.Error?.Key).IsEqualTo("Cancelled");
        await Assert.That((await Ctx.Variable.Get("after")).IsInitialized).IsFalse();
        await Assert.That(Errors).DoesNotContain("cancelled");
    }

    [Test]
    public async Task CancelOfAnEndedTask_AnswersItsResult()
    {
        await Load("Quick", Make.Step("return done", Make.Action(Ctx, "goal", "return", ("Data", "done"))));
        var task = await Started("Quick");
        await task.Wait();

        var cancelled = await Action("task", "cancel", ("Task", "%task%"));

        await Assert.That((await cancelled.Value())?.ToString()).IsEqualTo("done");
    }

    [Test]
    public async Task WaitForATask_AnswersItsResult()
    {
        await Load("Quick", Make.Step("sleep", Sleep(100)), Make.Step("return done", Make.Action(Ctx, "goal", "return", ("Data", "done"))));
        await Started("Quick");

        var waited = await Action("task", "wait", ("Task", "%task%"));

        await Assert.That((await waited.Value())?.ToString()).IsEqualTo("done");
    }

    [Test]
    public async Task WaitForAFailedTask_FailsTheStep()
    {
        await Load("Fails", Make.Step("throw", Make.Action(Ctx, "error", "throw", ("Message", "it broke"), ("Key", "Broke"))));
        await Started("Fails");

        var waited = await Action("task", "wait", ("Task", "%task%"));

        await Assert.That(waited.Error?.Key).IsEqualTo("Broke");
    }

    // a task written where a task was keeps it: %task.list% is every task written there, in order, the last %task%;
    // wait for %task.list% answers their results in that order; the actor lists each run once
    [Test]
    public async Task ATaskWrittenOverATask_KeepsIt_AndWaitForTheListAnswersAllInOrder()
    {
        await Load("First", Make.Step("sleep", Sleep(300)), Make.Step("return first", Make.Action(Ctx, "goal", "return", ("Data", "first"))));
        await Load("Second", Make.Step("return second", Make.Action(Ctx, "goal", "return", ("Data", "second"))));
        var caller = await Load("Caller",
            Make.Step("call First in parallel, write to %task%", InParallel("First"), Set("task", "%!data%")),
            Make.Step("call Second in parallel, write to %task%", InParallel("Second"), Set("task", "%!data%")));
        await (await caller.Start(Ctx)).IsSuccess();

        var task = (global::app.task.@this)(await Ctx.Variable.Get("task")).Peek()!;
        var written = task.list.Items(Ctx).Select(row => (global::app.task.@this)row.Peek()!).ToList();
        await Assert.That(written.Count).IsEqualTo(2);
        await Assert.That(written[1]).IsSameReferenceAs(task);
        await Assert.That(written[0].Goal.Name).IsEqualTo("First");
        await Assert.That(_app.actor.list.User.Task.list.Count()).IsLessThanOrEqualTo(2);

        var waited = await Action("task", "wait", ("List", "%task.list%"));

        var results = ((global::app.type.item.list.@this)(await waited.Value())!).Items(Ctx).ToList();
        await Assert.That((await results[0].Value())?.ToString()).IsEqualTo("first");
        await Assert.That((await results[1].Value())?.ToString()).IsEqualTo("second");
    }

    // a task's list holds the task itself: its debug dump writes without it, and %task.list% still answers every task
    // written there, the last itself
    [Test]
    public async Task ATaskKeptInAVariable_WritesItsDebugFace_AndItsListStillNavigates()
    {
        await Load("First", Make.Step("return first", Make.Action(Ctx, "goal", "return", ("Data", "first"))));
        await Load("Second", Make.Step("return second", Make.Action(Ctx, "goal", "return", ("Data", "second"))));
        var caller = await Load("Caller",
            Make.Step("call First in parallel, write to %task%", InParallel("First"), Set("task", "%!data%")),
            Make.Step("call Second in parallel, write to %task%", InParallel("Second"), Set("task", "%!data%")));
        await (await caller.Start(Ctx)).IsSuccess();
        var task = (global::app.task.@this)(await Ctx.Variable.Get("task")).Peek()!;

        var dump = await task.Debug(Ctx);

        await Assert.That(dump).Contains(task.Id.ToString());
        var waited = await Action("task", "wait", ("List", "%task.list%"));
        var results = ((global::app.type.item.list.@this)(await waited.Value())!).Items(Ctx).ToList();
        await Assert.That(results.Count).IsEqualTo(2);
        await Assert.That((await results[1].Value())?.ToString()).IsEqualTo("second");
    }

    // every other value replaces as it did: nothing written before it is kept
    [Test]
    public async Task ATextOrADictWrittenOverItsKind_Replaces()
    {
        await Ctx.Variable.Set("t", "one");
        await Ctx.Variable.Set("t", "two");
        await Ctx.Variable.Set("d", new Dictionary<string, object?> { ["a"] = 1 });
        await Ctx.Variable.Set("d", new Dictionary<string, object?> { ["b"] = 2 });

        await Assert.That((await (await Ctx.Variable.Get("t")).Value())?.ToString()).IsEqualTo("two");
        var d = await Ctx.Variable.Get("d");
        var dict = (global::app.type.item.@this)(await d.Value())!;
        await Assert.That((await dict.Get(d, "a")).IsInitialized).IsFalse();
        await Assert.That((await dict.Get(d, "b")).IsInitialized).IsTrue();
    }

    [Test]
    public async Task AHundredTasks_AllEnded_LeaveTheActorsListEmpty()
    {
        await Load("Quick", Make.Step("set n", Set("n", 1)));
        var call = InParallel("Quick");
        var tasks = new List<global::app.task.@this>();
        for (var i = 0; i < 100; i++)
            tasks.Add((global::app.task.@this)(await call.Start(Ctx)).Peek()!);

        foreach (var task in tasks) await (await task.Wait()).IsSuccess();

        await Assert.That(_app.actor.list.User.Task.list.Count()).IsEqualTo(0);
    }

    // ---- foreach in parallel ----

    // Loop: foreach %items% in parallel(<parallel>), call Each item=%item%, write to %task% — then the step after it
    private async Task<global::app.task.@this> Looped(object parallel)
    {
        await Ctx.Variable.Set("items", new List<object?> { "a", "b", "c" });
        var loop = await Load("Loop",
            Make.Step("foreach %items% in parallel, call Each, write to %task%",
                Make.Action(Ctx, "loop", "foreach", ("collection", "%items%"), Make.Param(Ctx, "item", "%item%", "variable"), ("Parallel", parallel)),
                Make.Call(Ctx, "Each"), Set("task", "%!data%")),
            Make.Step("set after", Set("after", "ran")));
        await (await loop.Start(Ctx)).IsSuccess();
        return (global::app.task.@this)(await Ctx.Variable.Get("task")).Peek()!;
    }

    [Test]
    public async Task AForeachInParallel_AnswersATask_AndItsResultIsCountAndComplete()
    {
        await Load("Each", Make.Step("sleep", Sleep(300)));

        var task = await Looped(true);

        // the step after the loop ran before its items ended
        await Assert.That(task.Ended.Value).IsFalse();
        await Assert.That((await (await Ctx.Variable.Get("after")).Value())?.ToString()).IsEqualTo("ran");
        var waited = await task.Wait();
        await waited.IsSuccess();
        var result = (global::app.type.item.dict.@this)(await waited.Value())!;
        await Assert.That(result.Get("count", Ctx)!.Peek()!.ToString()).IsEqualTo("3");
        await Assert.That(result.Get("complete", Ctx)!.Peek()!.ToString()).IsEqualTo("true");
    }

    // write to after a foreach keeps the loop's answer: one after another, {count, complete} — never the last call's
    [Test]
    public async Task AForeachsWriteTo_KeepsTheLoopsAnswer_NotTheLastCalls()
    {
        await Load("Each", Make.Step("return the item", Make.Action(Ctx, "goal", "return", ("Data", "%item%"))));
        await Ctx.Variable.Set("items", new List<object?> { "a", "b", "c" });
        var loop = await Load("Loop",
            Make.Step("foreach %items%, call Each, write to %r%",
                Make.Action(Ctx, "loop", "foreach", ("collection", "%items%"), Make.Param(Ctx, "item", "%item%", "variable")),
                Make.Call(Ctx, "Each"), Set("r", "%!data%")));

        await (await loop.Start(Ctx)).IsSuccess();

        var result = (global::app.type.item.dict.@this)(await (await Ctx.Variable.Get("r")).Value())!;
        await Assert.That(result.Get("count", Ctx)!.Peek()!.ToString()).IsEqualTo("3");
        await Assert.That(result.Get("complete", Ctx)!.Peek()!.ToString()).IsEqualTo("true");
    }

    // the builder writes no Item row for the default %item%: a loop read from such a .pr binds %item%, one after
    // another and in parallel
    [Test]
    public async Task AForeachWithNoItemRow_BindsItem_OneAfterAnother()
    {
        await Load("Each", Make.Step("keep the item", Set("seen", "%item%")));
        await Ctx.Variable.Set("items", new List<object?> { "a", "b", "c" });
        var loop = await Load("Loop",
            Make.Step("foreach %items%, call Each",
                Make.Action(Ctx, "loop", "foreach", ("collection", "%items%")), Make.Call(Ctx, "Each")));

        await (await loop.Start(Ctx)).IsSuccess();

        await Assert.That((await (await Ctx.Variable.Get("seen")).Value())?.ToString()).IsEqualTo("c");
    }

    [Test]
    public async Task AForeachWithNoItemRow_BindsItem_InParallel()
    {
        await Load("Each", Make.Step("return the item", Make.Action(Ctx, "goal", "return", ("Data", "%item%"))));
        await Ctx.Variable.Set("items", new List<object?> { "a", "b", "c" });
        var loop = await Load("Loop",
            Make.Step("foreach %items% in parallel, call Each, write to %task%",
                Make.Action(Ctx, "loop", "foreach", ("collection", "%items%"), ("Parallel", true)),
                Make.Call(Ctx, "Each"), Set("task", "%!data%")));

        await (await loop.Start(Ctx)).IsSuccess();
        var waited = await ((global::app.task.@this)(await Ctx.Variable.Get("task")).Peek()!).Wait();

        await waited.IsSuccess();
        var result = (global::app.type.item.dict.@this)(await waited.Value())!;
        await Assert.That(result.Get("count", Ctx)!.Peek()!.ToString()).IsEqualTo("3");
    }

    // A loop as the builder writes it — its collection a template row (%orders%) — runs its body once per element, in
    // parallel and one after another: each run's %item% is one element, and the loop answers how many ran.
    private async Task<(string Written, global::app.type.item.dict.@this Answer)> LoopedOver(object collection, bool inParallel, bool key = false)
    {
        var written = new System.IO.MemoryStream();
        _app.actor.list.User.Channel.Register(new global::app.channel.type.stream.@this(_app.actor.list.User.Channel,
            global::app.channel.list.@this.Output, written, global::app.channel.ChannelDirection.Output, ownsStream: false)
        { Mime = "text/plain", Framed = true });
        await Load("Each", Make.Step("write the item", Make.Action(Ctx, "output", "write", ("Data", key ? "%key%=%item%;" : "%item%;"))));
        var loopAction = Make.Action(Ctx, "loop", "foreach",
            new (string, object?)[] { Make.Template(Ctx, "collection", "%orders%") }
                .Concat(inParallel ? [("Parallel", (object?)new Dictionary<string, object?> { ["cpu"] = 2L })] : [])
                .Concat(key ? [Make.Param(Ctx, "key", "%key%", "variable")] : []).ToArray());
        // the collection is set by a step of the program, read back from its .pr as the program's is
        var loop = await Load("Loop",
            Make.Step("set %orders%", Set("orders", collection)),
            Make.Step("foreach %orders%, call Each, write to %r%", loopAction, Make.Call(Ctx, "Each"), Set("r", "%!data%")));

        await (await loop.Start(Ctx)).IsSuccess();
        var answered = await Ctx.Variable.Get("r");
        if ((await answered.Value()) is global::app.task.@this task) answered = await task.Wait();
        await answered.IsSuccess();
        return (System.Text.Encoding.UTF8.GetString(written.ToArray()), (global::app.type.item.dict.@this)(await answered.Value())!);
    }

    private async Task<string> Count(global::app.type.item.dict.@this answer) => answer.Get("count", Ctx)!.Peek()!.ToString()!;

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task AForeach_RunsItsBodyOncePerElement(bool inParallel)
    {
        var (written, answer) = await LoopedOver(new List<object?> { "a", "b", "c" }, inParallel);

        await Assert.That(await Count(answer)).IsEqualTo("3");
        foreach (var element in new[] { "a;", "b;", "c;" }) await Assert.That(written).Contains(element);
        await Assert.That(written).DoesNotContain("[");
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task AForeachOverADict_BindsKeyAndItem(bool inParallel)
    {
        var (written, answer) = await LoopedOver(new Dictionary<string, object?> { ["x"] = "1", ["y"] = "2" }, inParallel, key: true);

        await Assert.That(await Count(answer)).IsEqualTo("2");
        await Assert.That(written).Contains("x=1;");
        await Assert.That(written).Contains("y=2;");
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task AForeachOverNothing_CountsNone(bool inParallel)
    {
        var (_, answer) = await LoopedOver(new List<object?>(), inParallel);

        await Assert.That(await Count(answer)).IsEqualTo("0");
    }

    // in parallel the same write keeps the loop's task
    [Test]
    public async Task AForeachInParallelsWriteTo_KeepsTheLoopsTask()
    {
        await Load("Each", Make.Step("return the item", Make.Action(Ctx, "goal", "return", ("Data", "%item%"))));

        var task = await Looped(true);

        await Assert.That(task).IsTypeOf<global::app.task.@this>();
        await (await task.Wait()).IsSuccess();
    }

    // cpu caps how many run at once: at one, three 300 ms items take at least 900 ms
    [Test]
    public async Task AForeachInParallel_RunsAtMostCpuAtOnce()
    {
        await Load("Each", Make.Step("sleep", Sleep(300)));
        var clock = System.Diagnostics.Stopwatch.StartNew();

        await (await (await Looped(1)).Wait()).IsSuccess();

        await Assert.That(clock.ElapsedMilliseconds).IsGreaterThanOrEqualTo(880);
    }

    [Test]
    public async Task AnItemsFailure_IsTheLoopsTaskResult()
    {
        await Load("Each", Make.Step("fail", Make.Action(Ctx, "error", "throw", ("Message", "bad item"))));

        var waited = await (await Looped(true)).Wait();

        await waited.IsFailure();
        await Assert.That(waited.Error!.Message).Contains("bad item");
    }

    // parallel is a value: true is its default, false is not parallel, a number is how many at once, {cpu} says it
    [Test]
    public async Task Parallel_IsMadeFromWhatAProgramWrites()
    {
        global::app.type.item.parallel.@this? Made(object? raw)
            => global::app.type.item.parallel.@this.Create(raw, null, new global::app.data.@this("p", context: Ctx));
        var cores = System.Math.Max(1, (long)(System.Environment.ProcessorCount * 0.8));

        await Assert.That(Made(true)!.IsTruthy()).IsTrue();
        await Assert.That(Made(true)!.Cpu.ToInt64()).IsEqualTo(cores);
        await Assert.That(Made(false)!.IsTruthy()).IsFalse();
        await Assert.That(Made(2L)!.Cpu.ToInt64()).IsEqualTo(2L);
        await Assert.That(Made(0L)!.Cpu.ToInt64()).IsEqualTo(1L);
        var dict = (global::app.type.item.dict.@this)(await new global::app.data.@this("d",
            new Dictionary<string, object?> { ["cpu"] = 3L }, context: Ctx).Value())!;
        await Assert.That(Made(dict)!.Cpu.ToInt64()).IsEqualTo(3L);
    }
}
