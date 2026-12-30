using Disk = global::app.type.item.path.file.filesystem.@this;
using Place = global::app.type.item.path.file.place.@this;

namespace PLang.Tests.App.Goals;

/// <summary>What the loader asks the disk: a built goal's .pr is asked about twice (its stat, its bytes), a held one
/// once (its stat), and an event folder is listed with nobody asking first whether it is there. Counted in the app's own
/// filesystem, on the one path each test names.</summary>
public class LoaderAsksTests
{
    private string _root = null!;

    [Before(Test)]
    public void Setup()
    {
        _root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-asks-" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_root, ".build"));
        System.IO.File.WriteAllText(Source, "Start\n");
    }

    [After(Test)]
    public void Cleanup() => System.IO.Directory.Delete(_root, recursive: true);

    private string Source => System.IO.Path.Combine(_root, "Start.goal");
    private string Pr => System.IO.Path.Combine(_root, ".build", "start.pr");

    // the goal's .pr as the builder would write it
    private void Built(string pr = """{"name":"Start","path":"/Start.goal","step":[]}""") => System.IO.File.WriteAllText(Pr, pr);

    private void Changed() => Built("""{"name":"Start","path":"/Start.goal","step":[],"child":[{"name":"Added","path":"/Start.goal","step":[]}]}""");

    // A disk that writes down what it is asked.
    private sealed class Counting(Disk disk) : Disk(disk)
    {
        private readonly System.Collections.Concurrent.ConcurrentQueue<(string Ask, string At)> _asked = new();

        // run once, after a file's bytes are read and before they are handed on
        public System.Action<string>? AfterRead { get; set; }

        public int Asked(string ask, string at) => _asked.Count(each => each.Ask == ask && each.At == at);
        public void Forget() => _asked.Clear();

        protected internal override global::app.type.item.path.@this.StatInfo Stat(Place p, global::app.actor.context.@this context)
        {
            _asked.Enqueue(("stat", p.Absolute));
            return base.Stat(p, context);
        }

        protected internal override async Task<byte[]> Read(Place p)
        {
            _asked.Enqueue(("read", p.Absolute));
            var bytes = await base.Read(p);
            AfterRead?.Invoke(p.Absolute);
            return bytes;
        }

        protected internal override IEnumerable<global::app.type.item.path.file.@this> List(Place folder, string pattern, bool recursive, global::app.type.item.path.Entry? entry = null)
        {
            _asked.Enqueue(("list", folder.Absolute));
            return base.List(folder, pattern, recursive, entry);
        }
    }

    // What an app is made from, as the code is, but its disk counts.
    private sealed class Counted(global::app.origin.@this code) : global::app.origin.@this
    {
        public Counting Disk { get; private set; } = null!;

        public System.Threading.CancellationTokenSource Shutdown() => code.Shutdown();
        public Disk Filesystem(global::app.type.item.path.file.@this folder) => Disk = new Counting(code.Filesystem(folder));
        public bool Console => code.Console;
        public global::app.channel.list.@this? Channel => code.Channel;
        public void Wire(global::app.channel.list.@this channels) => code.Wire(channels);
        public global::app.actor.setting.@this? Setting => code.Setting;
        public global::app.actor.role.@this User => code.User;
        public Task<global::app.data.@this<global::app.module.identity.Identity>> Identity(global::app.actor.context.@this context) => code.Identity(context);
        public global::app.module.cache.ICache Cache(global::app.@this app) => code.Cache(app);
        public global::app.Mode Mode => code.Mode;
        public global::app.test.node.@this? Test => code.Test;
        public global::app.module.line.@this Line => code.Line;
        public int Depth => code.Depth;
        public global::app.type.list.@this type => code.type;
        public global::app.module.@this Module(global::app.@this app) => code.Module(app);
        public global::app.module.code.@this? Code => code.Code;
        public System.Threading.Tasks.ValueTask<IEnumerable<global::app.@event.@this>> @event(global::app.actor.role.@this role) => code.@event(role);
        public IEnumerable<global::app.type.item.path.@this> Events(global::app.@this app) => code.Events(app);
        public Task<global::app.data.@this?> Goal(global::app.type.item.path.@this source, global::app.@this app) => code.Goal(source, app);
        public System.Threading.Tasks.ValueTask<global::app.data.@this<global::app.type.item.@bool.@this>> Remove(global::app.module.@this module, global::app.actor.context.@this context)
            => code.Remove(module, context);
        public global::app.@this App(global::app.type.item.path.@this path, global::app.@this app) => code.App(path, app);
    }

    private (global::app.@this App, Counting Disk) Counted_()
    {
        var folder = new global::app.type.item.path.file.@this(_root,
            new global::app.type.@this("path", typeof(global::app.type.item.path.file.@this), "file"));
        var origin = new Counted(global::PLang.Tests.Root.Code(global::app.Wiring.console, _root));
        var app = new global::app.@this(folder, origin).Testing();
        return (app, origin.Disk);
    }

    private async Task<Goal> Loaded(global::app.@this app)
    {
        var loaded = await app.goal.Load(Source);
        await loaded.IsSuccess();
        return (Goal)(await loaded.Value())!;
    }

    [Test]
    public async Task AGoalLoadedOnce_AsksAboutItsPrTwice()
    {
        Built();
        var (app, disk) = Counted_();
        await using var _ = app;

        await Loaded(app);

        await Assert.That(disk.Asked("read", Pr)).IsEqualTo(1);
        // the loader's one stat, and the look a read of bytes takes before it opens the file
        await Assert.That(disk.Asked("stat", Pr)).IsBetween(1, 2);
    }

    [Test]
    public async Task AGoalLoadedAgainUnchanged_AsksOneStatAndReadsNothing()
    {
        Built();
        var (app, disk) = Counted_();
        await using var _ = app;
        var first = await Loaded(app);
        disk.Forget();

        await Assert.That(await Loaded(app)).IsSameReferenceAs(first);

        await Assert.That(disk.Asked("stat", Pr)).IsEqualTo(1);
        await Assert.That(disk.Asked("read", Pr)).IsEqualTo(0);
    }

    [Test]
    public async Task AHeldGoalCalledByItsName_AsksOneStatAndReadsNothing()
    {
        Built();
        var (app, disk) = Counted_();
        await using var _ = app;
        var first = await Loaded(app);
        disk.Forget();

        var found = await app.goal.list.Find("/Start");

        await Assert.That(await found.Value()).IsSameReferenceAs(first);
        // the load asked less than a second ago
        await Assert.That(disk.Asked("stat", Pr)).IsEqualTo(0);
        await Assert.That(disk.Asked("read", Pr)).IsEqualTo(0);
    }

    // a loop's calls ask the disk at most once for each second they take, however slow the machine
    [Test]
    public async Task AHeldGoalCalledInALoop_AsksTheDiskOnceASecond()
    {
        Built();
        var (app, disk) = Counted_();
        await using var _ = app;
        await Loaded(app);
        disk.Forget();
        var taken = System.Diagnostics.Stopwatch.StartNew();

        for (var i = 0; i < 1000; i++) await app.goal.list.Find("/Start");

        await Assert.That(disk.Asked("stat", Pr)).IsLessThanOrEqualTo(1 + (int)taken.Elapsed.TotalSeconds);
        await Assert.That(disk.Asked("read", Pr)).IsEqualTo(0);
    }

    [Test]
    public async Task AGoalChangedOnDisk_IsReadAgainOnce_AskedAsAFirstLoadIs()
    {
        Built();
        var (app, disk) = Counted_();
        await using var _ = app;
        var first = await Loaded(app);
        Changed();
        disk.Forget();

        var second = await Loaded(app);

        await Assert.That(second).IsNotSameReferenceAs(first);
        await Assert.That(disk.Asked("read", Pr)).IsEqualTo(1);
        // the stat that finds it changed stamps the read, and the read of bytes takes its own look
        await Assert.That(disk.Asked("stat", Pr)).IsBetween(1, 2);
    }

    [Test]
    public async Task AGoalChangedWhileItIsRead_IsReadAgainAtItsNextLoad()
    {
        Built();
        var (app, disk) = Counted_();
        await using var _ = app;
        disk.AfterRead = at =>
        {
            if (at != Pr) return;
            disk.AfterRead = null;
            Changed();
        };
        var first = await Loaded(app);
        await Assert.That(first.Child.Items().Count()).IsEqualTo(0).Because("the change came after its bytes were read");

        var second = await Loaded(app);

        await Assert.That(second.Child.Items().Select(goal => goal.Name).ToList()).Contains("Added");
    }

    [Test]
    public async Task AGoalWithNoPr_IsNotBuilt_AndWhatIsBoundBeforeALoadDoesNotRun()
    {
        var (app, _) = Counted_();
        await using var _app = app;
        var ran = 0;
        await app.actor.list.System.@event.Add(new global::app.@event.code.@this(app.goal.type, "load", global::app.@event.When.before,
            (item, _, context) => { if (item.ToString()!.EndsWith("start.pr")) ran++; return Task.FromResult(context.Ok()); },
            app.actor.list.System, global::app.@event.code.@this.Always));

        var loaded = await app.goal.Load(Source);

        await Assert.That(loaded.Error?.Key).IsEqualTo("GoalNotBuilt");
        await Assert.That(ran).IsEqualTo(0);
        // the same binding does run for a built one
        Built();
        await Loaded(app);
        await Assert.That(ran).IsEqualTo(1);
    }

    // ── a stat of the .pr that the gate doesn't answer yes to ──

    // the system's input, answering no to whatever it is asked
    private sealed class Refusing : global::app.channel.@this
    {
        private readonly global::app.actor.context.@this _context;
        public Refusing(global::app.channel.list.@this channels, global::app.actor.context.@this context) : base(channels)
        {
            _context = context;
            Name = "input";
            Direction = global::app.channel.ChannelDirection.Bidirectional;
        }
        public override Task<global::app.data.@this> Write(global::app.data.@this data, CancellationToken ct = default) => Task.FromResult(_context.Ok());
        public override Task<global::app.data.@this> Read(CancellationToken ct = default) => Task.FromResult(_context.Ok((object?)null));
        public override Task<global::app.data.@this> Ask(global::app.module.output.ask action, CancellationToken ct = default)
            => Task.FromResult(action.Context.Ok("n"));
    }

    // the system's input as a channel that takes a question and answers it later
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

    // at `pr` in the app, a link out of it to a built goal's .pr: the gate asks before anything of it is read, its stat too
    private string LinkedOut(string pr)
    {
        var outside = _root + "-outside";
        System.IO.Directory.CreateDirectory(outside);
        var target = System.IO.Path.Combine(outside, "target.pr");
        System.IO.File.WriteAllText(target, """{"name":"Start","path":"/Start.goal","step":[]}""");
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(pr)!);
        System.IO.File.CreateSymbolicLink(pr, target);
        return outside;
    }

    // from here on the system's refused check asks on its input, as a clause bound on the check says, and the answer
    // isn't there yet; the os's own handler, which answers a refusal first, is taken off
    private static async Task AsksLater(global::app.@this app)
    {
        var system = app.actor.list.System;
        system.Channel.Register(new Later(system.Channel, system.Context));
        await system.@event.Loaded();
        foreach (var os in system.@event.Items().Where(each => each.action?.Step?.Goal?.Name == "PermissionDenied").ToList()) os.Remove();
        var ask = Make.Action(system.Context, "output", "ask", ("Question", "may I?"));
        var clause = Make.Action(system.Context, "on", "error", Make.Recovery(system.Context, ask));
        var bind = Make.Goal(system.Context, "Bind", Make.Step("on error in action permission.check, ask user 'may I?'",
            Make.Action(system.Context, "on", "event", ("Event", "%!app.module.permission.check.on.error%"), ("When", "before"), ("Action", clause))));
        await (await bind.Start(system.Context)).IsSuccess();
    }

    private static async Task Denied(global::app.error.@this? error)
    {
        await Assert.That(error?.Key).IsEqualTo("PermissionDenied").Because(error?.Message ?? "no error");
        await Assert.That(((global::app.error.PermissionDenied)error!).Verb).IsEqualTo(global::app.type.item.path.verb.read);
    }

    [Test]
    public async Task ARefusedStatOfThePr_IsTheLoadsAnswer_NeverNotBuilt()
    {
        var outside = LinkedOut(Pr);
        try
        {
            var (app, disk) = Counted_();
            await using var _app = app;
            var system = app.actor.list.System;
            system.Channel.Register(new Refusing(system.Channel, system.Context));

            var loaded = await app.goal.Load(Source);

            await Denied(loaded.Error);
            await Assert.That(disk.Asked("read", Pr)).IsEqualTo(0);
        }
        finally { System.IO.Directory.Delete(outside, recursive: true); }
    }

    // a question that waits is no goal: the load's callers take a success as holding one, so it is refused here
    [Test]
    public async Task AStatOfThePrWhoseQuestionWaits_IsPermissionDenied()
    {
        var outside = LinkedOut(Pr);
        try
        {
            var (app, disk) = Counted_();
            await using var _app = app;
            await AsksLater(app);

            var loaded = await app.goal.Load(Source);

            await Assert.That(loaded.Exits).IsFalse();
            await Denied(loaded.Error);
            await Assert.That(disk.Asked("read", Pr)).IsEqualTo(0);
        }
        finally { System.IO.Directory.Delete(outside, recursive: true); }
    }

    // the same for a system event file: the load fails with that error, never passed over as if it had bound
    [Test]
    public async Task ASystemEventFileWhoseStatWaits_FailsTheLoad()
    {
        var (app, _) = Counted_();
        await using var _app = app;
        await AsksLater(app);
        // the file comes after the system's events loaded: the user's load is the first to run it
        System.IO.Directory.CreateDirectory(Events);
        System.IO.File.WriteAllText(System.IO.Path.Combine(Events, "Hello.goal"), "Hello\n");
        var outside = LinkedOut(System.IO.Path.Combine(Events, ".build", "hello.pr"));
        try
        {
            var user = app.actor.list.User;

            var thrown = await Assert.That(async () => await user.@event.Loaded()).Throws<global::app.error.AppException>();

            await Denied(thrown!.Error);
        }
        finally { System.IO.Directory.Delete(outside, recursive: true); }
    }

    // ── a name not found as written: the folder beside the caller is listed ──

    private async Task<(global::app.data.@this<global::app.goal.@this> found, Counting disk, global::app.@this app)> Sought(string area)
    {
        var (app, disk) = Counted_();
        var caller = Make.Goal(app.actor.list.User.Context, "Caller", "/area/Caller.goal");
        // the events are loaded first: what they list is theirs, not the find's
        await app.actor.list.System.@event.Loaded();
        disk.Forget();
        return (await app.goal.list.Find("Nowhere", caller), disk, app);
    }

    [Test]
    public async Task TheFolderBesideACaller_IsListedWithNobodyAskingWhetherItIsThere()
    {
        var area = System.IO.Path.Combine(_root, "area");
        System.IO.Directory.CreateDirectory(area);
        var (found, disk, app) = await Sought(area);
        await using var _ = app;

        await Assert.That(found.Error?.Key).IsEqualTo("GoalNotFound");
        await Assert.That(disk.Asked("list", area)).IsEqualTo(1);
        // the listing's own look at what it lists, and no other
        await Assert.That(disk.Asked("stat", area)).IsEqualTo(1);
    }

    [Test]
    public async Task AFolderBesideACallerThatIsNotThere_GivesGoalNotFound()
    {
        var area = System.IO.Path.Combine(_root, "area");
        var (found, _, app) = await Sought(area);
        await using var _app = app;

        await Assert.That(found.Error?.Key).IsEqualTo("GoalNotFound");
        await Assert.That(found.Error!.Message).StartsWith("goal 'Nowhere' was not found in /area/");
    }

    // the app's own system/event/, as the OS names it
    private string Events => System.IO.Path.Combine(_root, "system", "event");

    [Test]
    public async Task AnEventFolder_IsListedOnceForEachActor_AndNeverAskedWhetherItIsThereFirst()
    {
        System.IO.Directory.CreateDirectory(Events);
        var (app, disk) = Counted_();
        await using var _ = app;

        // the system's first, then the user's: two loads
        await app.actor.list.User.@event.Loaded();
        await app.actor.list.User.@event.Loaded();

        await Assert.That(disk.Asked("list", Events)).IsEqualTo(2);
        // the listing's own look at what it lists, and no other
        await Assert.That(disk.Asked("stat", Events)).IsEqualTo(2);
    }

    [Test]
    public async Task AnEventFolderThatIsNotThere_IsNoError()
    {
        var (app, disk) = Counted_();
        await using var _ = app;

        await app.actor.list.User.@event.Loaded();

        await Assert.That(disk.Asked("list", Events)).IsEqualTo(0);
        await Assert.That(disk.Asked("stat", Events)).IsBetween(1, 2).Because("once for each of the two actors that load");
    }
}
