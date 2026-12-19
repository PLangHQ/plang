using Verb = global::app.type.item.path.verb;

namespace PLang.Tests.App.FileSystem.PermissionTests;

/// Security probes (decision 48, fast-apps): (Q1) a sub app made at its maker's OWN root — its stores' folder is the
/// maker's .data — reaches none of it through the gate, nor does the maker. (Q2) a copy or move through the gate, by
/// where its ends are. Each asserts the SAFE behaviour: red is a hole.
public class SameRootSubAppProbeTests : System.IAsyncDisposable
{
    private readonly string root;
    private readonly string outside;
    private readonly global::app.@this app;
    private readonly Asking userChannel;

    public SameRootSubAppProbeTests()
    {
        root = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-sr-" + System.Guid.NewGuid().ToString("N")[..8])).FullName;
        outside = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-sr-out-" + System.Guid.NewGuid().ToString("N")[..8])).FullName;
        System.IO.File.WriteAllText(System.IO.Path.Combine(outside, "o.txt"), "outside");
        // NO Permission access here: every test below starts with a view that was never made
        app = global::PLang.Tests.Parent.App(root).TestSigning();
        userChannel = new Asking(app.actor.list.User.Channel, app.actor.list.User.Context);
        app.actor.list.User.Channel.Register(userChannel);
    }

    public async System.Threading.Tasks.ValueTask DisposeAsync()
    {
        await app.DisposeAsync();
        System.IO.Directory.Delete(outside, true);
        if (System.IO.Directory.Exists(root)) System.IO.Directory.Delete(root, true);
    }

    private sealed class Asking : global::app.channel.@this
    {
        private readonly global::app.actor.context.@this _ctx;
        public List<string> Questions { get; } = new();
        public string Answer { get; set; } = "n";
        public Asking(global::app.channel.list.@this channels, global::app.actor.context.@this ctx) : base(channels) { _ctx = ctx; Name = "input"; Direction = global::app.channel.ChannelDirection.Bidirectional; }
        public override Task<global::app.data.@this> Write(global::app.data.@this data, CancellationToken ct = default) => Task.FromResult(_ctx.Ok());
        public override Task<global::app.data.@this> Read(CancellationToken ct = default) => Task.FromResult(_ctx.Ok((object?)null));
        public override async Task<global::app.data.@this> Ask(global::app.module.output.ask action, CancellationToken ct = default)
        {
            Questions.Add((await action.Question!.Value())?.ToString() ?? "");
            return action.Context.Ok(Answer);
        }
    }

    private string At(params string[] parts) => System.IO.Path.Combine([root, .. parts]);
    private string Out(params string[] parts) => System.IO.Path.Combine([outside, .. parts]);
    private global::app.actor.context.@this User => app.actor.list.User.Context;
    private global::app.actor.context.@this System_ => app.actor.list.System.Context;
    private string StoreFile => At(".data", "setting", "data.sqlite");

    // a read/write/delete on the stores file as the given context: did the gate let it through, without an ask
    private static async Task<bool> Passes(global::app.actor.context.@this ctx, string path, Verb verb)
        => (await ctx.File(path).Authorize(verb, ctx)).Success;

    // ── Q1 a sub app at its maker's own root ──────────────────────────────────

    [Test]
    public async Task Q1a_ASubAppAtTheMakersRoot_NoActorReachesTheStoresThroughTheGate()
    {
        await using var sub = app.actor.list.User.Sub(root);
        // the sub's own stores folder IS the maker's .data
        await Assert.That(sub.filesystem.store.Absolute).IsEqualTo(app.filesystem.store.Absolute);

        // the stores folder is the app's own folder's exception: it goes to the app's accesses, which give none of it
        foreach (var context in new[] { sub.actor.list.System.Context, sub.actor.list.User.Context, System_, User })
        {
            foreach (var verb in new[] { Verb.read, Verb.write, Verb.delete })
                await Assert.That(await Passes(context, StoreFile, verb)).IsFalse();
            await Assert.That(await Passes(context, At(".data"), Verb.read)).IsFalse();
        }
        await Assert.That(userChannel.Questions.Count).IsEqualTo(0);
    }

    // identity decision 49: an app's identity is in its own store. This maker tests (its store is in memory), so a sub app
    // on its folder has a store of its own, in memory too: its own identity, never signing as the maker. (On disk, a sub
    // app on its maker's folder opens the maker's .data: SubAppFullPassProbeTests.D49_ASubOnItsMakersFolder_….)
    [Test]
    public async Task Q1d_ASubAppOfATestingMaker_OnItsFolder_SignsAsItsOwnIdentity_NotTheMakers()
    {
        await using var sub = app.actor.list.User.Sub(root);
        // each asked in its own app: the identity code's answer, from its own store
        var makers = await app.Identity();
        var subs = await sub.Identity();
        await Assert.That(sub.Mode.Value).IsEqualTo(global::app.Mode.Test);
        await Assert.That(subs.PublicKey).IsNotEqualTo(makers.PublicKey);
    }

    // ── Q2 the CopyTo / MoveTo ask path as a view's first touch ───────────────

    private string OsFile()
    {
        var os = app.filesystem.os.Absolute;
        return System.IO.Directory.EnumerateFiles(os, "*", System.IO.SearchOption.AllDirectories).First();
    }

    [Test]
    public async Task Q2a_ACopyFromOutsideTheRoot_IsRefused()
    {
        var copied = await User.File(Out("o.txt")).CopyTo(User.File(At("in.txt")), overwrite: true, subfolder: false, User);
        await Assert.That(userChannel.Questions.Count).IsEqualTo(0);       // nobody asked
        await Assert.That(copied.Error?.Key).IsEqualTo("PermissionDenied");
        await Assert.That(System.IO.File.Exists(At("in.txt"))).IsFalse();
    }

    [Test]
    public async Task Q2b_AUsersFirstTouchIsACopyFromTheOs_IsGrantedWithoutAnAsk()
    {
        var copied = await User.File(OsFile()).CopyTo(User.File(At("fromos.txt")), overwrite: true, subfolder: false, User);
        await Assert.That(userChannel.Questions.Count).IsEqualTo(0);
        await Assert.That(copied.Success).IsTrue();
        await Assert.That(System.IO.File.Exists(At("fromos.txt"))).IsTrue();
    }

    [Test]
    public async Task Q2c_AUsersFirstTouchIsACopyOrMoveIntoOrOutOfTheStores_IsRefusedWithNoAsk()
    {
        System.IO.Directory.CreateDirectory(At(".data"));
        System.IO.File.WriteAllText(At(".data", "a.txt"), "secret");
        System.IO.File.WriteAllText(At("mine.txt"), "mine");

        var into = await User.File(At("mine.txt")).CopyTo(User.File(At(".data", "b.txt")), overwrite: true, subfolder: false, User);
        var outOf = await User.File(At(".data", "a.txt")).CopyTo(User.File(At("stolen.txt")), overwrite: true, subfolder: false, User);
        var moveOut = await User.File(At(".data", "a.txt")).MoveTo(User.File(At("stolen2.txt")), overwrite: true, User);
        var moveIn = await User.File(At("mine.txt")).MoveTo(User.File(At(".data", "c.txt")), overwrite: true, User);

        await Assert.That(into.Success).IsFalse();
        await Assert.That(outOf.Success).IsFalse();
        await Assert.That(moveOut.Success).IsFalse();
        await Assert.That(moveIn.Success).IsFalse();
        await Assert.That(userChannel.Questions.Count).IsEqualTo(0);          // refused, never asked
        await Assert.That(System.IO.File.Exists(At("stolen.txt"))).IsFalse();
        await Assert.That(System.IO.File.Exists(At("stolen2.txt"))).IsFalse();
        await Assert.That(System.IO.File.Exists(At(".data", "b.txt"))).IsFalse();
        await Assert.That(System.IO.File.Exists(At(".data", "c.txt"))).IsFalse();
        await Assert.That(System.IO.File.Exists(At(".data", "a.txt"))).IsTrue();
    }

}
