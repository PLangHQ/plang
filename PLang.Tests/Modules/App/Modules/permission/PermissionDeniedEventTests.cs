using Make = global::PLang.Tests.Shared.Make;

namespace PLang.Tests.App.Modules.permission;

/// <summary>
/// The error a refusal fails with is the gate's own PermissionDenied: its path and verb read as <c>%!error.path%</c> and
/// <c>%!error.verb%</c> in a recovery, which is what the os's <c>system/event/PermissionDenied</c> asks with. A refusal
/// with the same key and no path (a consent said no to, a step's own throw) has nothing to ask for: the request is
/// refused, and the action's error stands as it was.
/// </summary>
public class PermissionDeniedEventTests
{
    private string _dir = null!;
    private global::app.@this _app = null!;

    [Before(Test)]
    public void Setup()
    {
        _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_denied_" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_dir);
        _app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
    }

    [After(Test)]
    public async Task Cleanup()
    {
        await _app.DisposeAsync();
        try { System.IO.Directory.Delete(_dir, true); } catch { /* best effort */ }
    }

    private global::app.actor.context.@this Ctx => _app.actor.list.User.Context;

    private async Task<global::app.goal.@this> Load(string name, params Make.StepDef[] steps)
    {
        var goal = await global::PLang.Tests.Shared.RealGoalLoad.ViaChannel(_app, Make.Goal(Ctx, name, "/" + name + ".goal", steps));
        _app.goal.list.Add(goal);
        return goal;
    }

    private global::app.goal.step.action.@this Set(string name, object? value)
        => Make.Action(Ctx, "variable", "set", Make.Param(Ctx, "Name", name, "variable"), ("Value", value));

    // the gate's refusal, asked as a step asks it: a place outside the app, for read
    private global::app.goal.step.action.@this Check(string absolute)
        => Make.Action(Ctx, "permission", "check",
            ("Path", new global::app.type.item.path.file.@this(absolute, _app.type.list["path"].Kinded("file")).Relative(Ctx)),
            ("Verb", "read"));

    [Test]
    public async Task TheGatesRefusal_ReadsItsPathAndVerb_InARecovery()
    {
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        var caller = await Load("Caller",
            Make.Step("check permission, on error keep its path and verb",
                Check(outside),
                Make.Action(Ctx, "on", "error", Make.Recovery(Ctx, Set("path", "%!error.path%"), Set("verb", "%!error.verb%")))));

        await caller.Start(Ctx);

        await Assert.That((await (await Ctx.Variable.Get("path")).Value())?.ToString()).IsNotNull().And.IsNotEmpty();
        await Assert.That((await (await Ctx.Variable.Get("verb")).Value())?.ToString()).IsEqualTo("read");
    }

    [Test]
    public async Task ARefusalWithNoPath_KeepsItsOwnError()
    {
        var caller = await Load("Caller",
            Make.Step("throw error key 'PermissionDenied'",
                Make.Action(Ctx, "error", "throw", ("Key", "PermissionDenied"), ("Message", "said no"), ("Status", 403))));

        var result = await caller.Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("PermissionDenied");
        await Assert.That(result.Error.Message).Contains("said no");
    }

    // The gate's refusal handed whole to `request permission for %!error%` in the step's recovery: the refusal asks the app
    // its place is in, whose handler gives; what it gave is kept, and the next check passes.
    [Test]
    public async Task TheGatesRefusal_HandedToRequest_AsksTheHolder()
    {
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        var system = _app.actor.list.System.Context;
        _app.goal.list.Add(Make.Goal(system, "HandlePermissionDenied", "/system/permission/HandlePermissionDenied.goal",
            Make.Step("give %identity% permission to %path%",
                Make.Action(system, "permission", "give", ("Identity", "%identity%"), ("Path", "%path%"))),
            Make.Step("return it", Make.Action(system, "goal", "return", ("Data", "%!data%")))));
        var caller = await Load("Caller",
            Make.Step("check permission, on error request permission for %!error%",
                Check(outside),
                Make.Action(Ctx, "on", "error", Make.Recovery(Ctx, Make.Action(Ctx, "permission", "request", ("Error", "%!error%"))))));
        var again = await Load("Again", Make.Step("check permission", Check(outside)));

        var asked = await caller.Start(Ctx);

        await Assert.That((await again.Start(Ctx)).Success).IsTrue().Because($"the request answered {asked.Error?.Key}: {asked.Error?.Message}");
    }

    // The os event as an event binding: on any action's error, before it stands, a clause that takes PermissionDenied,
    // requests permission for the error whole, then retries once. A step with no clause of its own that the gate refuses
    // is asked for, given by the holder's handler, and passes on the retry; an error with another key passes by.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ThePermissionDeniedBinding_RequestsAndRetries_AnyActionTheGateRefuses(bool refusedByTheGate)
    {
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        var system = _app.actor.list.System.Context;
        _app.goal.list.Add(Make.Goal(system, "HandlePermissionDenied", "/system/permission/HandlePermissionDenied.goal",
            Make.Step("give %identity% permission to %path% for this run",
                Make.Action(system, "permission", "give", ("Identity", "%identity%"), ("Path", "%path%"), ("Run", true))),
            Make.Step("return it", Make.Action(system, "goal", "return", ("Data", "%!data%")))));
        var clause = Make.Action(Ctx, "on", "error", ("Key", "PermissionDenied"), ("RetryCount", 1), ("Order", "GoalFirst"),
            Make.Recovery(Ctx, Make.Action(Ctx, "permission", "request", ("Error", "%!error%"))));
        var bound = await Make.Action(Ctx, "on", "event", ("Event", "%!app.type.action.on.error%"), ("When", "before"),
            ("Action", clause)).Start(Ctx);
        await bound.IsSuccess();
        var run = await Load("Run", refusedByTheGate
            ? Make.Step("check permission", Check(outside))
            : Make.Step("throw error key 'Other'", Make.Action(Ctx, "error", "throw", ("Key", "Other"), ("Message", "not a refusal"), ("Status", 500))));

        var result = await run.Start(Ctx);

        if (refusedByTheGate)
        {
            await result.IsSuccess();
            return;
        }
        await Assert.That(result.Error?.Key).IsEqualTo("Other");
        await Assert.That(result.Error?.Message).Contains("not a refusal");
    }

    // An error that only carries the key (a step's own throw, no refusal) handed to `request permission for %!error%` in
    // its recovery: the request's slot takes only a refusal and refuses it, and the action's own error stands.
    [Test]
    public async Task AnErrorWithTheKeyButNoRefusal_HandedToRequest_KeepsTheActionsError()
    {
        var caller = await Load("Caller",
            Make.Step("throw error key 'PermissionDenied', on error request permission for %!error%",
                Make.Action(Ctx, "error", "throw", ("Key", "PermissionDenied"), ("Message", "said no"), ("Status", 403)),
                Make.Action(Ctx, "on", "error", Make.Recovery(Ctx, Make.Action(Ctx, "permission", "request", ("Error", "%!error%"))))));

        var result = await caller.Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("PermissionDenied").Because(result.Error.Message);
        await Assert.That(result.Error.Message).Contains("said no");
    }
}
