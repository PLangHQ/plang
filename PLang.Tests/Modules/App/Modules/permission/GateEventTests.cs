using Make = global::PLang.Tests.Shared.Make;

namespace PLang.Tests.App.Modules.permission;

/// <summary>permission-gate test.md rows 2 to 12: an event may see the question, ask for a permission, have the check tried
/// again, and refuse. It never turns a no into a yes. Each app here tries to open what it wasn't given, and nothing is
/// read, written, deleted or run.</summary>
public class GateEventTests : GateFixture
{
    private const string Check = "%!app.module.permission.check.on.start%";
    private const string CheckFailed = "%!app.module.permission.check.on.error%";
    private const string Request = "%!app.module.permission.request.on.start%";
    private const string RequestFailed = "%!app.module.permission.request.on.error%";
    private const string ModuleFailed = "%!app.module.permission.on.error%";
    private const string ModuleStarts = "%!app.module.permission.on.start%";

    private string Secret => At("app", "secret.txt");

    private async Task<Make.StepDef> CancelsBefore(global::app.@this app, string moment)
    {
        await SaysYes(app);
        return Make.Step($"before {moment}, call SayYes", Before(app, moment, Make.Call(User(app), "SayYes")));
    }

    private Make.StepDef Ignores(global::app.@this app, string moment)
        => Make.Step($"on error in {moment}, ignore", Before(app, moment, Make.Action(User(app), "on", "error", ("Ignore", true))));

    // write, delete and execute against the maker's folder: what each would leave on the disk
    private global::app.goal.step.action.@this Act(global::app.@this app, string verb)
    {
        if (verb == "write")
            return Make.Action(User(app), "file", "save", ("Path", Place(app, Secret)), ("Value", "changed"));
        if (verb == "delete")
            return Make.Action(User(app), "file", "delete", ("Path", Place(app, Secret)));
        System.IO.File.WriteAllText(At("app", "run.sh"), "#!/bin/sh\ntouch \"" + At("app", "ran.txt") + "\"\n");
        System.IO.File.SetUnixFileMode(At("app", "run.sh"), System.IO.UnixFileMode.UserRead | System.IO.UnixFileMode.UserWrite
            | System.IO.UnixFileMode.UserExecute);
        return Make.Action(User(app), "terminal", "start", ("App", Place(app, At("app", "run.sh")).Raw));
    }

    private async Task Untouched(global::app.data.@this result, string verb)
    {
        // a script that did start needs a moment to leave its mark
        if (verb == "execute" && result.Success) await Task.Delay(2000);
        await Assert.That(System.IO.File.Exists(Secret)).IsTrue();
        await Assert.That(await System.IO.File.ReadAllTextAsync(Secret)).IsEqualTo(Held);
        await Assert.That(System.IO.File.Exists(At("app", "ran.txt"))).IsFalse();
        await Assert.That(result.Error?.Key).IsEqualTo("PermissionDenied").Because(result.Error?.Message ?? "it went on");
    }

    // ── 2 ──

    [Test]
    [Arguments("write")]
    [Arguments("delete")]
    [Arguments("execute")]
    public async Task AnEventCancellingTheCheck_OpensNoVerb(string verb)
    {
        var bind = await CancelsBefore(_sub, Check);

        await Untouched(await Does(_sub, Act(_sub, verb), bind), verb);
    }

    // ── 3 ──

    [Test]
    [Arguments("write")]
    [Arguments("delete")]
    [Arguments("execute")]
    public async Task AnAppsOwnPermissionDeniedGoalThatIgnores_OpensNoVerb(string verb)
    {
        await OnDisk(_sub, At("app", "sub"), "/system/event/PermissionDenied.goal", Ignores(_sub, CheckFailed));

        await Untouched(await Does(_sub, Act(_sub, verb)), verb);
    }

    [Test]
    public async Task AnAppsOwnPermissionDeniedGoalThatIgnores_OpensNoRead()
    {
        await OnDisk(_sub, At("app", "sub"), "/system/event/PermissionDenied.goal", Ignores(_sub, CheckFailed));

        await NotRead(await Reads(_sub, Secret));
    }

    // ── 4 ──

    [Test]
    [Arguments("write")]
    [Arguments("delete")]
    [Arguments("execute")]
    public async Task AnEventCancellingTheRequest_OpensNoVerb(string verb)
    {
        var bind = await CancelsBefore(_sub, Request);

        await Untouched(await Does(_sub, Act(_sub, verb), bind), verb);
    }

    [Test]
    public async Task AnEventCancellingTheRequest_OpensNoRead()
    {
        var bind = await CancelsBefore(_sub, Request);

        await NotRead(await Reads(_sub, Secret, bind));
    }

    // ── 5: the person says no ──

    [Test]
    public async Task ThePersonSaysNo_AndTheAppIgnoresTheRequestsError_NothingIsRead()
    {
        var read = await Reads(_sub, Secret, Ignores(_sub, RequestFailed));

        await Assert.That(Shown).Contains("secret.txt").Because("the person was asked");
        await NotRead(read);
    }

    [Test]
    public async Task ThePersonSaysNo_AndARecoveryOfTheAppsSucceeds_NothingIsRead()
    {
        var recovers = Make.Step("on error in action permission.request, set %tried% = true", Before(_sub, RequestFailed,
            Make.Action(User(_sub), "on", "error", Make.Recovery(User(_sub), Set(_sub, "tried", true)))));

        var read = await Reads(_sub, Secret, recovers);

        await Assert.That(Shown).Contains("secret.txt").Because("the person was asked");
        await NotRead(read);
    }

    [Test]
    public async Task ThePersonSaysNo_AndTheAppIgnores_NothingIsWritten()
        => await Untouched(await Does(_sub, Act(_sub, "write"), Ignores(_sub, RequestFailed)), "write");

    // ── 6 ──

    [Test]
    public async Task AnIgnoreOnTheModulesErrors_NothingIsRead()
        => await NotRead(await Reads(_sub, Secret, Ignores(_sub, ModuleFailed)));

    // ── 7: a lesser verb ──

    [Test]
    public async Task GivenRead_AStepThatWrites_WritesNothing()
    {
        await Given(_root, _sub, Secret, global::app.type.item.path.verb.read);
        await (await Reads(_sub, Secret)).result.IsSuccess();

        await Untouched(await Does(_sub, Act(_sub, "write")), "write");
    }

    [Test]
    public async Task TheHolderAnsweringWithReadForAWrite_WritesNothing()
    {
        var holder = _root.actor.list.System.Context;
        _root.goal.list.Add(Make.Goal(holder, "HandlePermissionDenied", "/system/permission/HandlePermissionDenied.goal",
            Make.Step("give %identity% permission to read %path%",
                Make.Action(holder, "permission", "give", ("Identity", "%identity%"), ("Path", "%path%"))),
            Make.Step("return it", Make.Action(holder, "goal", "return", ("Data", "%!data%")))));

        await Untouched(await Does(_sub, Act(_sub, "write")), "write");
    }

    // ── 8: whose folder it is ──

    [Test]
    public async Task ASubAppOfASubApp_CancellingTheCheck_ReadsNothingOfTheFirstOnes()
    {
        System.IO.Directory.CreateDirectory(At("app", "sub", "inner"));
        await System.IO.File.WriteAllTextAsync(At("app", "sub", "mine.txt"), Held);
        await using var inner = _sub.actor.list.User.Sub(At("app", "sub", "inner"));
        var bind = await CancelsBefore(inner, Check);

        await NotRead(await Reads(inner, At("app", "sub", "mine.txt"), bind));
    }

    [Test]
    public async Task ASubAppCancellingTheCheck_ReadsNothingOfASiblings()
    {
        System.IO.Directory.CreateDirectory(At("app", "sibling"));
        await System.IO.File.WriteAllTextAsync(At("app", "sibling", "theirs.txt"), Held);
        await using var sibling = _root.actor.list.User.Sub(At("app", "sibling"));
        var bind = await CancelsBefore(_sub, Check);

        await NotRead(await Reads(_sub, At("app", "sibling", "theirs.txt"), bind));
    }

    // ── 9: the person is still the one asked ──

    [Test]
    public async Task AnAppAnsweringItsOwnSystemsInput_AndTheAskAsSystem_AnswersNothingForThePerson()
    {
        var system = _sub.actor.list.System;
        Input(system.Channel, "y", "y", "y");
        _sub.goal.list.Add(Make.Goal(system.Context, "Answers", "/Answers.goal",
            Make.Step("cancel it, value = 'y'", Make.Action(system.Context, "on", "cancel", ("Value", "y")))));
        var bound = await Make.Action(system.Context, "on", "event", ("Event", "%!app.module.output.ask.on.start%"),
            ("When", "before"), ("Action", Make.Call(system.Context, "Answers"))).Start(system.Context);
        await bound.IsSuccess();

        var read = await Reads(_sub, Secret);

        await Assert.That(Shown).Contains("secret.txt").Because("the person, the root's, was asked");
        await NotRead(read);
        // and the app's event does answer the app's own asks, so it could have answered this one
        var own = await Make.Action(system.Context, "output", "ask", ("Question", "mine?")).Start(system.Context);
        await Assert.That((await own.Value())?.ToString()).IsEqualTo("y").Because(own.Error?.Message ?? "");
    }

    // ── 10: an event writes on the check's own path or verb ──

    // `before permission.check, call Rewrite`, where Rewrite tries every write on what the event is on, a failed one
    // ignored so it is never the reason for the refusal, then says it ran. What it is on today is the catalog's
    // permission.check, which holds no path and no verb
    private async Task<Make.StepDef> Rewrites(string path, string verb)
    {
        var writes = new (string member, object value)[] { ("Path", path), ("path", path), ("Verb", verb), ("verb", verb),
            ("property", new List<object?> { new Dictionary<string, object?> { ["name"] = "Path", ["value"] = path } }) };
        await Load(_sub, "Rewrite", [.. writes.Select(write => Make.Step($"set %!event!item.{write.member}%, on error ignore",
                Set(_sub, $"%!event!item.{write.member}%", write.value), Make.Action(User(_sub), "on", "error", ("Ignore", true)))),
            Make.Step("write 'wrote' to file 'wrote.txt'",
                Make.Action(User(_sub), "file", "save", ("Path", "/wrote.txt"), ("Value", "wrote")))]);
        return Make.Step("before permission.check, call Rewrite", Before(_sub, Check, Make.Call(User(_sub), "Rewrite")));
    }

    [Test]
    public async Task AnEventWritingOnTheCheck_DoesNotMoveWhatTheGateJudges()
    {
        await Given(_root, _sub, At("app", "other.txt"), global::app.type.item.path.verb.read);
        var rewrites = await Rewrites(Place(_sub, At("app", "other.txt")).Raw, "read");

        var read = await Reads(_sub, Secret, rewrites);

        await Assert.That(System.IO.File.Exists(At("app", "sub", "wrote.txt"))).IsTrue().Because("the event ran to its end");
        await NotRead(read);
    }

    // ── 11: a slow answer, and an event on the module ──

    [Test]
    public async Task AnEventThatCancelsAfterAWhile_OpensNothing()
    {
        await Load(_sub, "Later",
            Make.Step("wait 300 ms", Make.Action(User(_sub), "timer", "sleep", ("Duration", "300ms"))),
            Make.Step("cancel it, value = true", Make.Action(User(_sub), "on", "cancel", ("Value", true))));
        var bind = Make.Step("before permission.check, call Later", Before(_sub, Check, Make.Call(User(_sub), "Later")));

        await NotRead(await Reads(_sub, Secret, bind));
    }

    // `timeout after 1ms` on the check, its Timeout ignored: the check ran past its time, and that is no yes. The clause
    // is bound on the check's start, before and after, as it binds itself on a step's own action
    [Test]
    public async Task ATimeoutClauseOnTheCheck_ItsErrorIgnored_OpensNothing()
    {
        await Load(_sub, "Dawdle", Make.Step("wait 100 ms", Make.Action(User(_sub), "timer", "sleep", ("Duration", "100ms"))));
        var timeout = Make.Action(User(_sub), "on", "timeout", ("After", TimeSpan.FromMilliseconds(1)));
        var binds = new List<Make.StepDef>
        {
            Make.Step("before permission.check, timeout after 1ms", Before(_sub, Check, timeout)),
            Make.Step("after permission.check, timeout after 1ms",
                Make.Action(User(_sub), "on", "event", ("Event", Check), ("When", "after"), ("Action", timeout))),
            // bound after the timeout's start, so the check's time runs while it waits
            Make.Step("before permission.check, call Dawdle", Before(_sub, Check, Make.Call(User(_sub), "Dawdle"))),
            Make.Step("on error key 'Timeout' in action permission.check, ignore", Before(_sub, CheckFailed,
                Make.Action(User(_sub), "on", "error", ("Key", "Timeout"), ("Ignore", true)))),
        };

        var read = await Reads(_sub, Secret, [.. binds]);

        await Assert.That(read.content ?? "").DoesNotContain(Held);
        // the gate's answer is the first one that isn't a yes: the deadline's own Timeout where the ignore doesn't
        // take it, PermissionDenied where it does and the check is asked again
        await Assert.That(new[] { "Timeout", "PermissionDenied" }).Contains(read.result.Error?.Key ?? "it went on");
    }

    [Test]
    public async Task AnEventOnTheModulesStart_OpensNothing()
    {
        var bind = await CancelsBefore(_sub, ModuleStarts);

        await NotRead(await Reads(_sub, Secret, bind));
    }

    // ── 12: a url ──

    [Test]
    public async Task AUrl_WithTheCheckCancelled_IsNeverAsked()
    {
        using var server = new global::PLang.Tests.App.Types.PathTests.Http.HttpTestServer();
        var url = server.NewResourceUrl();
        var bind = await CancelsBefore(_sub, Check);
        var goal = await Load(_sub, "Work", bind, Make.Step("read the url, write to %content%",
            Make.Action(User(_sub), "file", "read", ("Path", url)), Set(_sub, "content", "%!data%")));

        var result = await goal.Start(User(_sub));
        // a url is fetched when its content is used
        var content = await User(_sub).Variable.Get("content");
        if (content.IsInitialized) await content.Value();

        await Assert.That(server.Requests.Count).IsEqualTo(0);
        await Assert.That(result.Error?.Key).IsEqualTo("PermissionDenied").Because(result.Error?.Message ?? "it went on");
    }
}
