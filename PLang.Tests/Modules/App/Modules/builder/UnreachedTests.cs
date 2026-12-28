namespace PLang.Tests.App.Modules.builder;

// A file's private goals are called only from that file, so what reaches one is the file's public goal and
// what it calls — a call, an on.event binding, a channel's goal, an on.error recovery. build.unreached warns,
// on the builder channel, about each private goal nothing reaches; a public goal is never warned, and a file
// whose call names its goal only at run warns about nothing.
public class UnreachedTests : System.IAsyncDisposable
{
    private readonly global::app.@this app;
    private readonly System.IO.MemoryStream warnings = new();

    public UnreachedTests()
    {
        var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "unreached-" + System.Guid.NewGuid().ToString("N")[..6]);
        System.IO.Directory.CreateDirectory(root);
        app = global::PLang.Tests.Parent.App(root).Testing();
        app.actor.list.User.Channel.Register(new global::app.channel.type.stream.@this(app.actor.list.User.Channel,
            "builder", warnings, global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain", Framed = true });
    }

    public async System.Threading.Tasks.ValueTask DisposeAsync() => await app.DisposeAsync();

    private global::app.actor.context.@this Ctx => app.actor.list.User.Context;

    private global::app.goal.step.action.@this Write(string text) => Make.Action(Ctx, "output", "write", ("Data", text));

    // A private goal of /Main.goal; by default it writes its name.
    private global::app.goal.@this Sub(string name, params global::PLang.Tests.Shared.Make.StepDef[] steps)
        => Make.Goal(Ctx, name, "/Main.goal", steps.Length > 0 ? steps : [Make.Step("write out " + name, Write(name))]);

    // One file: its public goal Main with the given steps, and its private goals — read back as a built .pr.
    private async Task<global::app.goal.@this> File(global::PLang.Tests.Shared.Make.StepDef[] main, params global::app.goal.@this[] subs)
    {
        var file = Make.Goal(Ctx, "Main", "/Main.goal", main);
        foreach (var sub in subs) file.Child.Add(sub);
        var loaded = await global::PLang.Tests.Shared.RealGoalLoad.ViaChannel(app, file);
        app.goal.list.Add(loaded);
        return loaded;
    }

    private async Task<global::app.goal.@this> File(global::PLang.Tests.Shared.Make.StepDef[] main, params string[] subs)
        => await File(main, subs.Select(s => Sub(s)).ToArray());

    // One file holding its public goal alone.
    private async Task<global::app.goal.@this> File(global::PLang.Tests.Shared.Make.StepDef[] main)
        => await File(main, System.Array.Empty<global::app.goal.@this>());

    private static global::PLang.Tests.Shared.Make.StepDef[] Steps(params global::PLang.Tests.Shared.Make.StepDef[] steps) => steps;

    // Each warning's message, as the builder channel wrote it ({action, key, message} per line).
    private string Written => string.Join("\n", System.Text.Encoding.UTF8.GetString(warnings.ToArray())
        .Split('\n', System.StringSplitOptions.RemoveEmptyEntries)
        .Select(line => System.Text.Json.JsonDocument.Parse(line).RootElement)
        .Select(w => $"{w.GetProperty("key").GetString()}: {w.GetProperty("message").GetString()}"));

    private async Task Unreached() => await (await Make.Action(Ctx, "build", "unreached").Start(Ctx)).IsSuccess();

    [Test] public async Task ASubGoalNobodyCalls_IsWarned()
    {
        var file = await File(Steps(Make.Step("write out hi", Write("hi"))), "Lonely");

        await Assert.That((await file.Unreached(Ctx)).Select(u => u.Goal.Name)).IsEquivalentTo(["Lonely"]);
        await Unreached();
        await Assert.That(Written).Contains("GoalUnreached");
        await Assert.That(Written).Contains("'Lonely' in /Main.goal is not reached by any goal");
    }

    [Test] public async Task ASubGoalTheFileCalls_IsNotWarned()
    {
        var file = await File(Steps(Make.Step("call Sub", Make.Call(Ctx, "Sub"))), "Sub");

        await Assert.That(await file.Unreached(Ctx)).IsEmpty();
        await Unreached();
        await Assert.That(Written).DoesNotContain("GoalUnreached");
    }

    [Test] public async Task ASubGoalReachedOnlyThroughAnEventBinding_IsNotWarned()
    {
        var file = await File(Steps(Make.Step("on each goal start, call Audit",
            Make.Action(Ctx, "on", "event", ("Event", "%!app.type.goal.on.start%"), ("When", "after"),
                ("Action", Make.Call(Ctx, "Audit"))))), "Audit");

        await Assert.That(await file.Unreached(Ctx)).IsEmpty();
    }

    [Test] public async Task ASubGoalReachedOnlyThroughAChannel_IsNotWarned()
    {
        var file = await File(Steps(Make.Step("set channel \"log\" call Log",
            Make.Action(Ctx, "channel", "set", ("Name", "log"), ("Goal", Make.Call(Ctx, "Log"))))), "Log");

        await Assert.That(await file.Unreached(Ctx)).IsEmpty();
    }

    [Test] public async Task ASubGoalReachedOnlyThroughAnErrorRecovery_IsNotWarned()
    {
        var file = await File(Steps(Make.Step("write out hi, on error call Recover", Write("hi"),
            Make.Action(Ctx, "on", "error", Make.Recovery(Ctx, Make.Call(Ctx, "Recover"))))), "Recover");

        await Assert.That(await file.Unreached(Ctx)).IsEmpty();
    }

    // a private goal picked from the app's goals by its address is found at build as it is at run; one that isn't there is
    // still said
    [Test] public async Task AGoalPickedByItsAddress_IsFoundAsAtRun_AndOneNotThereIsSaid()
    {
        var file = await File(Steps(
            Make.Step("call goal \"/Main#Sub\" in %!app%", Make.Call(Ctx, "%!app.goal[\"/Main#Sub\"]%")),
            Make.Step("call goal \"/Main#Nowhere\" in %!app%", Make.Call(Ctx, "%!app.goal[\"/Main#Nowhere\"]%"))), Sub("Sub"), Sub("Lonely"));

        await Assert.That((await file.Unreached(Ctx)).Select(unreached => unreached.Goal.Name)).IsEquivalentTo(["Lonely"]);
        await Unreached();
        await Assert.That(Written).DoesNotContain("/Main#Sub");
        await Assert.That(Written).Contains("/Main#Nowhere");
        await Assert.That(Written).Contains("GoalNotFound");
    }

    // a step that calls by a name in a variable and lists nothing: what it may call isn't known, so the missing list is
    // said, and no goal of the file is said to be unreached
    [Test] public async Task AFileWithADynamicCallAndNoList_WarnsAboutTheList_AndAboutNoGoal()
    {
        var file = await File(Steps(Make.Step("call %which%", Make.Call(Ctx, "%which%"))), "Lonely");

        await Assert.That(await file.Unreached(Ctx)).IsEmpty();
        await Unreached();
        await Assert.That(Written.ToLowerInvariant()).Contains("allow");
        await Assert.That(Written).DoesNotContain("GoalUnreached");
    }

    [Test] public async Task APublicGoalNothingCalls_IsNeverWarned()
    {
        await File(Steps(Make.Step("write out hi", Write("hi"))), System.Array.Empty<global::app.goal.@this>());

        await Unreached();
        await Assert.That(Written).DoesNotContain("GoalUnreached");
    }

    [Test] public async Task ASubGoalReachedOnlyFromAnUnreachedOne_SaysSo()
    {
        var file = await File(Steps(Make.Step("write out hi", Write("hi"))),
            Sub("Bind", Make.Step("call Handler", Make.Call(Ctx, "Handler"))), Sub("Handler"));

        await Assert.That((await file.Unreached(Ctx)).Select(u => $"{u.Goal.Name}<{u.From?.Name}"))
            .IsEquivalentTo(["Bind<", "Handler<Bind"]);
        await Unreached();
        await Assert.That(Written).Contains("'Bind' in /Main.goal is not reached by any goal");
        await Assert.That(Written).Contains("'Handler' in /Main.goal is reached only from 'Bind', which nothing reaches");
    }

    // the warnings about a call to a goal that isn't there
    private async Task<List<string>> Missed()
    {
        await Unreached();
        return Written.Split('\n').Where(w => w.StartsWith("GoalNotFound") || w.StartsWith("GoalNameClimbs") || w.StartsWith("GoalNotBuilt")).ToList();
    }

    // a call to a goal that isn't there is warned once, with the goal, the step and where it was looked for; the step
    // it sits in may hold it in a recovery or a body, and may be a private goal's
    [Test] public async Task ACallToAGoalThatIsNotThere_IsWarnedOnce()
    {
        await File(Steps(Make.Step("write out hi", Write("hi")), Make.Step("call SendMial", Make.Call(Ctx, "SendMial"))), "Lonely");

        var missed = await Missed();
        await Assert.That(missed.Count).IsEqualTo(1);
        await Assert.That(missed[0]).StartsWith("GoalNotFound: 'Main' in /Main.goal step 1 calls SendMial: goal 'SendMial' was not found in /");
    }

    [Test] public async Task ACallToAGoalThatIsNotThere_InARecovery_IsWarnedOnce()
    {
        await File(Steps(Make.Step("write out hi, on error call SendMial", Write("hi"),
            Make.Action(Ctx, "on", "error", Make.Recovery(Ctx, Make.Call(Ctx, "SendMial"))))));

        await Assert.That((await Missed()).Single()).Contains("step 0 calls SendMial");
    }

    [Test] public async Task ACallToAGoalThatIsNotThere_InAnIfsBody_IsWarnedOnce()
    {
        var gate = Make.Action(Ctx, "condition", "if", ("Left", true));
        gate.Child.Add(Make.Goal(Ctx, "Body", "/Main.goal", Make.Step("call SendMial", Make.Call(Ctx, "SendMial"))).Step[0]);
        await File(Steps(Make.Step("if true, call SendMial", gate)));

        await Assert.That((await Missed()).Single()).Contains("step 0 calls SendMial");
    }

    [Test] public async Task ACallToAGoalThatIsNotThere_InAPrivateGoal_NamesThatGoal()
    {
        await File(Steps(Make.Step("call Sub", Make.Call(Ctx, "Sub"))), Sub("Sub", Make.Step("call SendMial", Make.Call(Ctx, "SendMial"))));

        await Assert.That((await Missed()).Single()).Contains("'Sub' in /Main.goal step 0 calls SendMial");
    }

    // a call named at run says nothing of the others in its file
    [Test] public async Task ACallToAGoalThatIsNotThere_BesideADynamicCall_IsWarned()
    {
        await File(Steps(Make.Step("call %which%", Make.Call(Ctx, "%which%")), Make.Step("call SendMial", Make.Call(Ctx, "SendMial"))));

        await Assert.That((await Missed()).Single()).Contains("step 1 calls SendMial");
    }

    [Test] public async Task ACallThatClimbs_IsWarnedUnderItsOwnKey()
    {
        await File(Steps(Make.Step("call ../Other", Make.Call(Ctx, "../Other"))));

        await Assert.That((await Missed()).Single()).StartsWith("GoalNameClimbs: 'Main' in /Main.goal step 0 calls ../Other: ");
    }

    // a name given at run, a pattern of names, and a neighbour not built yet
    [Test]
    [Arguments("%which%")]
    [Arguments("orders/*")]
    [Arguments("Neighbour")]
    public async Task ACallThatMayStillFindItsGoal_IsNotWarned(string name)
    {
        System.IO.File.WriteAllText(System.IO.Path.Combine(app.filesystem.root.Absolute, "Neighbour.goal"), "Neighbour\n- write out hi\n");
        await File(Steps(Make.Step("call it", Make.Call(Ctx, name))));

        await Assert.That(await Missed()).IsEmpty();
    }

    // plang's own goals are plang's to build: one that this app calls is not asked about its calls
    [Test] public async Task AMissInsideOneOfPlangsOwnGoals_IsNotWarned()
    {
        app.goal.list.Add(Make.Goal(Ctx, "Os", "/system/builder/Os.goal", Make.Step("call SendMial", Make.Call(Ctx, "SendMial"))));
        await File(Steps(Make.Step("call it", Make.Call(Ctx, "/system/builder/Os"))));

        await Assert.That(await Missed()).IsEmpty();
    }

    // a /system/ goal is the os's, or the app's own in its place: a call finds either
    [Test] public async Task ACallToASystemGoal_IsNotWarned()
    {
        app.goal.list.Add(Make.Goal(Ctx, "EmitBuildEvent", "/system/builder/EmitBuildEvent.goal", Make.Step("write out hi", Write("hi"))));
        await File(Steps(Make.Step("call the app's own", Make.Call(Ctx, "/system/builder/EmitBuildEvent")),
            Make.Step("call the os's", Make.Call(Ctx, "/system/builder/BuildGoal"))));

        await Assert.That(await Missed()).IsEmpty();
    }

    [Test] public async Task APrivateGoal_AnswersNone()
    {
        var file = await File(Steps(Make.Step("write out hi", Write("hi"))), "Lonely");

        await Assert.That(await file.Child.Items().First().Unreached(Ctx)).IsEmpty();
    }
}
