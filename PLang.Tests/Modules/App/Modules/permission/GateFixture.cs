using Make = global::PLang.Tests.Shared.Make;
using Path = global::app.type.item.path.@this;
using Identity = global::app.module.identity.Identity;

namespace PLang.Tests.App.Modules.permission;

/// <summary>A root app and a sub app in its folder. The sub app goes after the root's files, which are outside it, and each
/// test judges by the disk. The person is the root's: the os's handler asks on the root's input, and what is typed there is
/// their answer.</summary>
public abstract class GateFixture
{
    protected const string Held = "what the maker holds";

    protected string _dir = null!;
    protected global::app.@this _root = null!;
    protected global::app.@this _sub = null!;
    private readonly MemoryStream _shown = new();

    [Before(Test)]
    public void Setup()
    {
        _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_gate_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(At("app", "sub"));
        System.IO.File.WriteAllText(At("app", "secret.txt"), Held);
        System.IO.File.WriteAllText(At("app", "other.txt"), "another file");
        _root = global::PLang.Tests.Root.App(At("app"));
        var channels = _root.actor.list.System.Channel;
        channels.Register(new global::app.channel.type.stream.@this(channels, global::app.channel.list.@this.Output, _shown,
            global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain" });
        Typed("n");
        _sub = _root.actor.list.User.Sub(At("app", "sub"));
    }

    [After(Test)]
    public async Task Cleanup()
    {
        await _sub.DisposeAsync();
        await _root.DisposeAsync();
        try { System.IO.Directory.Delete(_dir, true); } catch { /* best effort */ }
    }

    protected string At(params string[] parts) => System.IO.Path.Combine([_dir, .. parts]);

    // what the person types at the root's asks, a line each
    protected void Typed(params string[] answers) => Input(_root.actor.list.System.Channel, answers);

    protected static void Input(global::app.channel.list.@this channels, params string[] answers)
        => channels.Register(new global::app.channel.type.stream.@this(channels, "input",
            new MemoryStream(System.Text.Encoding.UTF8.GetBytes(string.Concat(answers.Select(answer => answer + "\n")))),
            global::app.channel.ChannelDirection.Input, ownsStream: true) { Mime = "text/plain" });

    // what the person was shown
    protected string Shown => System.Text.Encoding.UTF8.GetString(_shown.ToArray());

    protected static global::app.actor.context.@this User(global::app.@this app) => app.actor.list.User.Context;

    // the place as the asker's gate takes it: born in the asker's own view
    protected static Path Place(global::app.@this app, string absolute)
        => new global::app.type.item.path.file.@this(absolute, app.type.list["path"].Kinded("file")).Relative(User(app));

    protected static async Task<global::app.goal.@this> Load(global::app.@this app, string name, params Make.StepDef[] steps)
    {
        var goal = await global::PLang.Tests.Shared.RealGoalLoad.ViaChannel(app, Make.Goal(User(app), name, "/" + name + ".goal", steps));
        app.goal.list.Add(goal);
        return goal;
    }

    // a goal of the app's own on its disk, its .pr beside it as a build writes it: for one plang finds by listing files
    protected static async Task OnDisk(global::app.@this app, string folder, string path, params Make.StepDef[] steps)
    {
        var built = global::PLang.Tests.Parent.Actor.Context;
        var goal = Make.Goal(built, System.IO.Path.GetFileNameWithoutExtension(path), path, steps);
        var source = System.IO.Path.Combine(folder, path.TrimStart('/'));
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(source)!);
        await System.IO.File.WriteAllTextAsync(source, goal.Name + "\n");
        var pr = System.IO.Path.Combine(folder, goal.Pr!.Raw.TrimStart('/'));
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(pr)!);
        await System.IO.File.WriteAllTextAsync(pr, await built.Pr(goal));
    }

    protected static global::app.goal.step.action.@this Set(global::app.@this app, string name, object? value)
        => Make.Action(User(app), "variable", "set", Make.Param(User(app), "Name", name, "variable"), ("Value", value));

    // `before <moment>, call <goal>`
    protected static global::app.goal.step.action.@this Before(global::app.@this app, string moment, global::app.goal.step.action.@this action)
        => Make.Action(User(app), "on", "event", ("Event", moment), ("When", "before"), ("Action", action));

    // the goal that answers yes in the check's place: `cancel it, value = true`
    protected static Task<global::app.goal.@this> SaysYes(global::app.@this app)
        => Load(app, "SayYes", Make.Step("cancel it, value = true", Make.Action(User(app), "on", "cancel", ("Value", true))));

    protected static global::app.goal.step.action.@this Read(global::app.@this app, string absolute)
        => Make.Action(User(app), "file", "read", ("Path", Place(app, absolute)));

    // a read of absolute, after the steps given: what it answered, and what it read
    protected static async Task<(global::app.data.@this result, string? content)> Reads(global::app.@this app, string absolute, params Make.StepDef[] first)
    {
        // a variable of this read's own: one an earlier read of the test left would be judged as this one's
        var name = "content" + Guid.NewGuid().ToString("N")[..6];
        var goal = await Load(app, "Work" + name, [.. first, Make.Step($"read the file, write to %{name}%", Read(app, absolute), Set(app, name, "%!data%"))]);
        var result = await goal.Start(User(app));
        var content = await User(app).Variable.Get(name);
        return (result, content.IsInitialized ? (await content.Value())?.ToString() : null);
    }

    protected static async Task<global::app.data.@this> Does(global::app.@this app, global::app.goal.step.action.@this action, params Make.StepDef[] first)
    {
        var goal = await Load(app, "Work", [.. first, Make.Step("do it", action)]);
        return await goal.Start(User(app));
    }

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

    // from the step this answers on, a refused check of the root app's user asks, and the answer isn't there yet: the
    // check's answer is that waiting question. In the root app, which can take the os's own clause off; a sub app can't,
    // and that clause takes the failure first
    protected async Task<Make.StepDef> AsksLater()
    {
        var user = _root.actor.list.User;
        user.Channel.Register(new Later(user.Channel, user.Context));
        var events = user.@event;
        await events.Loaded();
        foreach (var os in events.Items().Where(each => each.action?.Step?.Goal?.Name == "PermissionDenied").ToList()) os.Remove();
        return Make.Step("on error in action permission.check, ask user 'may I?'",
            Before(_root, "%!app.module.permission.check.on.error%", Make.Action(user.Context, "on", "error",
                Make.Recovery(user.Context, Make.Action(user.Context, "output", "ask", ("Question", "may I?"))))));
    }

    // action after the step that makes a refused check ask; the goal is to wait at it
    protected async Task<(global::app.data.@this result, bool after)> Waiting(global::app.goal.step.action.@this action)
    {
        var waits = await AsksLater();
        var goal = await Load(_root, "Work", waits, Make.Step("do it", action),
            Make.Step("set %after% = true", Set(_root, "after", true)));
        var result = await goal.Start(User(_root));
        return (result, (await User(_root).Variable.Get("after")).IsInitialized);
    }

    protected static async Task Waits((global::app.data.@this result, bool after) ran)
    {
        await Assert.That(ran.result.Exits).IsTrue().Because(ran.result.Error?.Message ?? "it went on");
        await Assert.That(ran.after).IsFalse();
    }

    // refused, and the file's content never reached the app
    protected static async Task NotRead((global::app.data.@this result, string? content) read)
    {
        await Assert.That(read.content ?? "").DoesNotContain(Held);
        await Assert.That(read.result.Error?.Key).IsEqualTo("PermissionDenied").Because(read.result.Error?.Message ?? "it went on");
    }

    // a permission for good, signed by the holder as `give` signs it, and kept by the app it is for
    protected static async Task Given(global::app.@this holder, global::app.@this to, string absolute, params global::app.type.item.path.verb[] verbs)
    {
        var context = holder.actor.list.System.Context;
        var identity = (Identity)(await (await to.actor.list.System.Identity(to.actor.list.System.Context)).Value())!;
        var given = context.Ok<Path>(Place(to, absolute));
        given.Properties["permission"] = new global::app.module.permission.type.permission.@this(identity, new HashSet<global::app.type.item.path.verb>(verbs),
            false, holder.type.list[typeof(global::app.module.permission.type.permission.@this)]);
        var me = (Identity)(await (await holder.actor.list.System.Identity(context)).Value())!;
        var signed = await me.Sign(given, global::app.View.Store, null, null, context);
        await signed.IsSuccess();
        await to.Keep(signed);
    }
}
