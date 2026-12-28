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
            Make.Step("give %identity% permission to %path% for good",
                Make.Action(system, "permission", "give", [("Identity", "%identity%"), ("Path", "%path%"), .. system.ForGood()])),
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
                Make.Action(system, "permission", "give", [("Identity", "%identity%"), ("Path", "%path%"), .. system.ForTheRun()])),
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

    // A save to a url, redirected: the holder is asked about the whole address, so its yes lets the save go on there. Its no
    // is an error that names only the origin when a secret was saved, since a server can write the secret into the address.
    [Test]
    [Arguments(true, true, 307)]
    [Arguments(true, false, 307)]
    [Arguments(false, true, 307)]
    [Arguments(false, true, 303)]
    [Arguments(false, false, 307)]
    public async Task ASaveRedirected_AsksAboutTheWholeAddress_AndANoNamesOnlyTheOrigin_ForASecret(bool gives, bool isSecret, int status)
    {
        const string password = "Zq7xK-only-in-the-secret";
        using var server = new global::PLang.Tests.App.Types.PathTests.Http.HttpTestServer();
        var end = server.NewResourceUrl();
        var start = server.MapRedirect(status, end + "?echo=" + password);
        _app.TestIdentity();
        await _app.Give(global::app.type.item.path.@this.Resolve(start, Ctx));
        await BindOnTheGate();
        Holder(gives, "write");
        await Ctx.Variable.Set(new global::app.data.@this("saved", isSecret
            ? new global::app.type.item.sensitive.@this(password, _app.type.list[typeof(global::app.type.item.sensitive.@this)]) : "nothing secret", context: Ctx));
        var run = await Load("Run", Make.Step("save %saved% to the url",
            Make.Action(Ctx, "file", "save", ("Path", start), ("Value", "%saved%"))));

        var result = await run.Start(Ctx);

        if (gives)
        {
            await result.IsSuccess();
            using var client = new System.Net.Http.HttpClient();
            await Assert.That(await client.GetStringAsync(end)).IsEqualTo(isSecret ? password : "nothing secret");
            return;
        }
        await Assert.That(result.Error?.Key).IsEqualTo("PermissionDenied").Because(result.Error?.Message ?? "it went on");
        await Assert.That(server.Requests.Count).IsEqualTo(1);
        if (!isSecret) return;
        await Assert.That(result.Error!.Message).Contains(server.BaseAddress.GetLeftPart(UriPartial.Authority));
        await Assert.That(result.Error.Message).DoesNotContain("/contract");
        using var written = new System.IO.MemoryStream();
        await (await _app.type.list.Plang.Encode(written, result, Ctx, global::app.View.Debug)).IsSuccess();
        await Assert.That(System.Text.Encoding.UTF8.GetString(written.ToArray())).DoesNotContain(password);
    }

    // The holder's handler: gives verb for this run and returns what it gave, or refuses
    private void Holder(bool gives, string verb = "read")
    {
        var system = _app.actor.list.System.Context;
        _app.goal.list.Add(Make.Goal(system, "HandlePermissionDenied", "/system/permission/HandlePermissionDenied.goal", gives
            ? [Make.Step($"give %identity% permission to {verb} %path% for this run",
                   Make.Action(system, "permission", "give", [("Identity", "%identity%"), ("Path", "%path%"),
                       ("Verbs", new List<object?> { verb }), .. system.ForTheRun()])),
               Make.Step("return it", Make.Action(system, "goal", "return", ("Data", "%!data%")))]
            : [Make.Step("throw refused", Make.Action(system, "error", "throw", ("Key", "PermissionDenied"), ("Message", "refused"), ("Status", 403)))]));
    }

    // %name% counts each start of the catalog action at `moment` (…on.start)
    private async Task Counted(string name, string moment)
    {
        await Ctx.Variable.Set(name, new List<object?>());
        _app.goal.list.Add(Make.Goal(Ctx, "Count" + name, Make.Step("add 1 to %" + name + "%",
            Make.Action(Ctx, "list", "add", Make.Param(Ctx, "ListName", name, "variable"), ("Value", 1)))));
        await (await Make.Action(Ctx, "on", "event", ("Event", moment), ("When", "before"), ("Action", Make.Call(Ctx, "Count" + name))).Start(Ctx)).IsSuccess();
    }

    private async Task<int?> Count(string name) => ((await (await Ctx.Variable.Get(name)).Value()) as global::app.type.item.list.@this)?.CountRaw;

    // the os event's clause, bound on the gate's own moment: the refusal is born in the gate's permission.check action. The
    // os event as it ships (on any action) is taken off first, so the binding here is the only one that asks
    private async Task BindOnTheGate()
    {
        var events = _app.actor.list.User.@event;
        await events.Loaded();
        var os = events.Items().Where(e => e.action?.Step?.Goal?.Name == "PermissionDenied").ToList();
        await Assert.That(os.Count).IsEqualTo(1).Because("the os event binds once, on the user");
        foreach (var e in os) e.Remove();
        await BindTheClause();
    }

    private async Task BindTheClause()
        => await (await Make.Action(Ctx, "on", "event", ("Event", "%!app.module.permission.check.on.error%"), ("When", "before"),
            ("Action", Make.Action(Ctx, "on", "error", ("Key", "PermissionDenied"), ("RetryCount", 1), ("Order", "GoalFirst"),
                Make.Recovery(Ctx, Make.Action(Ctx, "permission", "request", ("Error", "%!error%")))))).Start(Ctx)).IsSuccess();

    private global::app.goal.step.action.@this Read(string absolute)
        => Make.Action(Ctx, "file", "read",
            ("Path", new global::app.type.item.path.file.@this(absolute, _app.type.list["path"].Kinded("file")).Relative(Ctx)));

    // Bound on the gate's moment: a refused read is asked for once, the retry runs the check again, not the read, and the
    // read goes on with what was given
    [Test]
    public async Task BoundOnTheGate_ARefusedRead_IsAskedOnce_AndTheReadGoesOn()
    {
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(outside)!);
        await System.IO.File.WriteAllTextAsync(outside, "what A holds");
        Holder(gives: true);
        await BindOnTheGate();
        await Counted("asks", "%!app.module.permission.request.on.start%");
        await Counted("reads", "%!app.module.file.read.on.start%");
        var run = await Load("Run", Make.Step("read the file", Read(outside)));

        var result = await run.Start(Ctx);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("what A holds");
        await Assert.That(await Count("asks")).IsEqualTo(1);
        await Assert.That(await Count("reads")).IsEqualTo(1);
    }

    // Bound on the gate's moment: a refusal the holder refuses is asked once, and the actions around the read (a goal
    // call, as a sub app's start is) ask nothing: the refusal is theirs only as an error they fail with
    [Test]
    public async Task BoundOnTheGate_AnEnclosingAction_AsksNothing()
    {
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(outside)!);
        await System.IO.File.WriteAllTextAsync(outside, "what A holds");
        Holder(gives: false);
        await BindOnTheGate();
        await Counted("asks", "%!app.module.permission.request.on.start%");
        await Counted("checks", "%!app.module.permission.check.on.start%");
        await Counted("reads", "%!app.module.file.read.on.start%");
        await Load("Inner", Make.Step("read the file", Read(outside)));
        var outer = await Load("Outer", Make.Step("call Inner", Make.Call(Ctx, "Inner")));

        var result = await outer.Start(Ctx);

        await Assert.That(result.Error?.Key).IsEqualTo("PermissionDenied");
        await Assert.That(await Count("asks")).IsEqualTo(1).Because($"checks {await Count("checks")}, reads {await Count("reads")}: {result.Error}");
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
