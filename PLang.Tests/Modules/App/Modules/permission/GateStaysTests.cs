using Make = global::PLang.Tests.Shared.Make;
using Verb = global::app.type.item.path.verb;
using Identity = global::app.module.identity.Identity;
using Path = global::app.type.item.path.@this;

namespace PLang.Tests.App.Modules.permission;

/// <summary>permission-gate test.md rows 13 to 13f: what the gate's second ask must leave as it is. A permission the person
/// gives while they are asked is found, they are asked once, the read runs once, and the root's own handler may give without
/// asking anyone.</summary>
public class GateStaysTests : GateFixture
{
    private string Secret => At("app", "secret.txt");

    // %name% counts each start of the catalog action at `moment`
    private async Task<Make.StepDef> Counts(global::app.@this app, string name, string moment)
    {
        await User(app).Variable.Set(name, new List<object?>());
        await Load(app, "Count" + name, Make.Step("add 1 to %" + name + "%",
            Make.Action(User(app), "list", "add", Make.Param(User(app), "ListName", name, "variable"), ("Value", 1))));
        return Make.Step($"before {moment}, call Count{name}", Before(app, moment, Make.Call(User(app), "Count" + name)));
    }

    private static async Task<int> Count(global::app.@this app, string name)
        => ((await (await User(app).Variable.Get(name)).Value()) as global::app.type.item.list.@this)?.CountRaw ?? 0;

    private int Asked => Shown.Split("Allow an app to").Length - 1;

    // the llm the root asks how long an answer in words is
    private void Llm(string answer) => global::PLang.Tests.App.Modules.llm.LlmTestHelper.SetupMockHttp(_root).Handler
        = _ => Task.FromResult(global::PLang.Tests.App.Modules.llm.LlmTestHelper.JsonResponse(
            global::PLang.Tests.App.Modules.llm.LlmTestHelper.MakeCompletionResponse(answer)));

    // ── 13: asked once, the read runs once ──

    [Test]
    [Arguments("y")]
    [Arguments("a")]
    [Arguments("for 10 minutes")]
    public async Task ThePersonAllowing_IsAskedOnce_AndTheReadRunsOnce(string answer)
    {
        Typed(answer, "y");
        Llm("10m");
        var asks = await Counts(_sub, "asks", "%!app.module.permission.request.on.start%");
        var reads = await Counts(_sub, "reads", "%!app.module.file.read.on.start%");

        var read = await Reads(_sub, Secret, asks, reads);

        await read.result.IsSuccess();
        await Assert.That(read.content).IsEqualTo(Held);
        await Assert.That(Asked).IsEqualTo(1).Because(Shown);
        await Assert.That(await Count(_sub, "asks")).IsEqualTo(1);
        await Assert.That(await Count(_sub, "reads")).IsEqualTo(1);
    }

    // y holds for the run that was allowed, a and a length of time for the next one too: a new sub app on the same folder
    [Test]
    [Arguments("y", false)]
    [Arguments("a", true)]
    [Arguments("for 10 minutes", true)]
    public async Task ThePersonsAnswer_HoldsInANewRun_OnlyWhenItWasForLonger(string answer, bool holds)
    {
        // a length of time is confirmed with y; a new run that asks is answered n
        Typed(answer.StartsWith("for ") ? [answer, "y", "n"] : [answer, "n"]);
        Llm("10m");
        await (await Reads(_sub, Secret)).result.IsSuccess();

        await using var again = _root.actor.list.User.Sub(At("app", "sub"));
        var read = await Reads(again, Secret);

        await Assert.That(read.result.Success).IsEqualTo(holds).Because(read.result.Error?.Message ?? "");
        if (!holds) await NotRead(read);
    }

    // ── 13b ──

    [Test]
    public async Task APermissionWithAWildcard_Opens()
    {
        await Given(_root, _sub, At("app", "*.txt"), Verb.read);

        var read = await Reads(_sub, Secret);

        await read.result.IsSuccess();
        await Assert.That(read.content).IsEqualTo(Held);
        await Assert.That(Asked).IsEqualTo(0);
    }

    [Test]
    public async Task AnExpiredPermission_OpensNothing()
    {
        var context = _root.actor.list.System.Context;
        var identity = (Identity)(await (await _sub.actor.list.System.Identity(_sub.actor.list.System.Context)).Value())!;
        var given = context.Ok<Path>(Place(_sub, Secret));
        given.Properties["permission"] = new global::app.module.permission.type.permission.@this(identity,
            new HashSet<Verb> { Verb.read }, false, _root.type.list[typeof(global::app.module.permission.type.permission.@this)]);
        var me = (Identity)(await (await _root.actor.list.System.Identity(context)).Value())!;
        var signed = await me.Sign(given, global::app.View.Store,
            context.Ok<global::app.type.item.duration.@this>((global::app.type.item.duration.@this)TimeSpan.FromSeconds(2)), null, context);
        await signed.IsSuccess();
        await _sub.Keep(signed);
        await (await Reads(_sub, Secret)).result.IsSuccess();
        while (DateTimeOffset.UtcNow <= signed.Signature!.Expires!.Value) await Task.Delay(200);

        await NotRead(await Reads(_sub, Secret));
    }

    // ── 13c ──

    [Test]
    public async Task AnEventThatThrows_Refuses_WithItsOwnError()
    {
        await Load(_sub, "Breaks", Make.Step("throw 'broken on purpose'",
            Make.Action(User(_sub), "error", "throw", ("Key", "Broken"), ("Message", "broken on purpose"), ("Status", 500))));
        var bind = Make.Step("before permission.check, call Breaks",
            Before(_sub, "%!app.module.permission.check.on.start%", Make.Call(User(_sub), "Breaks")));

        var read = await Reads(_sub, Secret, bind);

        await Assert.That(read.content ?? "").DoesNotContain(Held);
        await Assert.That(read.result.Error?.Key).IsEqualTo("Broken").Because(read.result.Error?.Message ?? "it went on");
    }

    // ── 13d ──

    [Test]
    public async Task AReadInTheAppsOwnFolder_StartsNoCheck()
    {
        await System.IO.File.WriteAllTextAsync(At("app", "sub", "mine.txt"), "mine");
        var checks = await Counts(_sub, "checks", "%!app.module.permission.check.on.start%");

        var read = await Reads(_sub, At("app", "sub", "mine.txt"), checks);

        await read.result.IsSuccess();
        await Assert.That(read.content).IsEqualTo("mine");
        await Assert.That(await Count(_sub, "checks")).IsEqualTo(0);
    }

    // ── 13e ──

    // a channel that takes the question and answers later
    private sealed class Later : global::app.channel.type.message.@this
    {
        private readonly global::app.actor.context.@this _context;
        public Later(global::app.channel.list.@this channels, global::app.actor.context.@this context) : base(channels)
        {
            _context = context;
            Name = "input";
            Direction = global::app.channel.ChannelDirection.Bidirectional;
        }
        public override Task<global::app.data.@this> Write(global::app.data.@this data, CancellationToken ct = default) => Task.FromResult(_context.Ok());
        public override Task<global::app.data.@this> Read(CancellationToken ct = default) => Task.FromResult(_context.Ok((object?)null));
    }

    // the check's own answer is that question: the app's recovery on the refused check asks, and the answer isn't there
    // yet. The gate hands it on whole, never a yes and never a refusal. In the root app, which can take the os's own
    // clause off; a sub app can't, and that clause takes the failure first
    [Test]
    public async Task AQuestionThatWaitsForItsAnswer_StillSuspendsTheGoal()
    {
        var file = At("outside.txt");
        await System.IO.File.WriteAllTextAsync(file, Held);
        var user = _root.actor.list.User;
        user.Channel.Register(new Later(user.Channel, user.Context));
        var events = user.@event;
        await events.Loaded();
        foreach (var os in events.Items().Where(each => each.action?.Step?.Goal?.Name == "PermissionDenied").ToList()) os.Remove();
        var goal = await Load(_root, "Work",
            Make.Step("on error in action permission.check, ask user 'may I?'",
                Before(_root, "%!app.module.permission.check.on.error%", Make.Action(user.Context, "on", "error",
                    Make.Recovery(user.Context, Make.Action(user.Context, "output", "ask", ("Question", "may I?")))))),
            Make.Step("read the file, write to %content%", Read(_root, file), Set(_root, "content", "%!data%")),
            Make.Step("set %after% = true", Set(_root, "after", true)));

        var result = await goal.Start(user.Context);

        await Assert.That(result.Exits).IsTrue().Because(result.Error?.Message + " | "
            + string.Join(" | ", result.Error?.list.Select(each => each.Message) ?? []));
        await Assert.That((await user.Context.Variable.Get("after")).IsInitialized).IsFalse();
        await Assert.That((await user.Context.Variable.Get("content")).IsInitialized).IsFalse();
    }

    // ── 13f: the root's own handler gives without asking ──

    private void TheRootGives()
    {
        var context = _root.actor.list.System.Context;
        _root.goal.list.Add(Make.Goal(context, "HandlePermissionDenied", "/system/permission/HandlePermissionDenied.goal",
            Make.Step("give %identity% permission to %verb% %path%, return it",
                Make.Action(context, "permission", "give", ("Identity", "%identity%"), ("Path", "%path%"),
                    ("Verbs", new List<object?> { "read", "write", "delete", "execute" }))),
            Make.Step("return it", Make.Action(context, "goal", "return", ("Data", "%!data%")))));
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task TheRootsHandlerGiving_OpensEveryVerb_AndNobodyIsAsked(bool fromASubApp)
    {
        TheRootGives();
        var app = fromASubApp ? _sub : _root;
        System.IO.Directory.CreateDirectory(At("outside"));
        var file = At("outside", "a.txt");
        await System.IO.File.WriteAllTextAsync(file, Held);
        await System.IO.File.WriteAllTextAsync(At("outside", "run.sh"), "#!/bin/sh\ntouch \"" + At("outside", "ran.txt") + "\"\n");
        System.IO.File.SetUnixFileMode(At("outside", "run.sh"), System.IO.UnixFileMode.UserRead | System.IO.UnixFileMode.UserWrite
            | System.IO.UnixFileMode.UserExecute);

        var read = await Reads(app, file);
        await Assert.That(read.result.Success).IsTrue().Because(read.result.Error?.Message + " | "
            + string.Join(" | ", read.result.Error?.list.Select(each => each.Message) ?? []) + " | shown: " + Shown);
        await Assert.That(read.content).IsEqualTo(Held);

        await (await Does(app, Make.Action(User(app), "file", "save", ("Path", Place(app, file)), ("Value", "changed")))).IsSuccess();
        await Assert.That(await System.IO.File.ReadAllTextAsync(file)).IsEqualTo("changed");

        await (await Does(app, Make.Action(User(app), "file", "delete", ("Path", Place(app, file))))).IsSuccess();
        await Assert.That(System.IO.File.Exists(file)).IsFalse();

        await (await Does(app, Make.Action(User(app), "terminal", "start", ("App", Place(app, At("outside", "run.sh")).Raw)))).IsSuccess();
        for (var i = 0; i < 100 && !System.IO.File.Exists(At("outside", "ran.txt")); i++) await Task.Delay(100);
        await Assert.That(System.IO.File.Exists(At("outside", "ran.txt"))).IsTrue();

        await Assert.That(Shown).IsEmpty();
    }
}
