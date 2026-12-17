using IdentityRecord = global::app.module.identity.Identity;

namespace PLang.Tests.Runtime.App.IdentityLeak;

/// Security probes (fast-apps full pass, decision 92): a sub app's identity is the one in the store of the folder it
/// sits on (identity decision 49), its
/// runtime bindings are held on its own actors (26), what it shares with its maker is refused to change (36–41), it
/// tests from its birth when its maker tests (84). Each test asserts the SAFE behaviour: red is a hole (or, where the
/// name says LATENT, a hole no door reaches yet).
public class SubAppFullPassProbeTests : System.IAsyncDisposable
{
    private const string Key = "test-private-key";   // TestSigning's key mock hands every pair this private key

    private readonly string dir;
    private readonly List<global::app.@this> born = new();

    public SubAppFullPassProbeTests()
    {
        dir = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-fp-" + System.Guid.NewGuid().ToString("N")[..8])).FullName;
    }

    public async System.Threading.Tasks.ValueTask DisposeAsync()
    {
        foreach (var b in born) await b.DisposeAsync();
        try { System.IO.Directory.Delete(dir, true); } catch { /* best effort */ }
    }

    // an app made from the code, in a folder of its own, on disk (not testing)
    private global::app.@this Maker(string name = "maker")
    {
        var path = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(dir, name)).FullName;
        var app = new global::app.@this(path).TestSigning();
        born.Add(app);
        return app;
    }

    private global::app.@this SubOf(global::app.actor.@this actor, string? path = null, bool open = true)
    {
        var sub = new global::app.@this(path ?? actor.App.filesystem.root.Absolute, actor).TestSigning();
        if (open) sub.test.list.Open(sub.actor.list.User);
        born.Add(sub);
        return sub;
    }

    private static async Task<global::app.data.@this> Run(global::app.actor.context.@this ctx, string formal)
        => await (await ctx.Action(formal)).Start(ctx);

    // what an identity writes, in every view a step's value goes out in (only plang's databases, the store view, keep
    // its key)
    private static async Task<string> Written(IdentityRecord identity, global::app.actor.context.@this ctx)
    {
        var written = new System.Text.StringBuilder();
        foreach (var view in new[] { global::app.View.Out, global::app.View.Snapshot, global::app.View.Debug })
        {
            using var stream = new System.IO.MemoryStream();
            await (await ctx.App.type.list.Plang.Encode(stream, ctx.Ok(identity), ctx, view)).IsSuccess();
            written.Append(System.Text.Encoding.UTF8.GetString(stream.ToArray()));
        }
        return written.ToString();
    }

    // the identity a variable answers in its app (%MyIdentity%: the identity code's answer, asked there)
    private static async Task<IdentityRecord> Loaded(string variable, global::app.actor.context.@this ctx)
        => (IdentityRecord)(await (await ctx.Variable.Get(variable)).Held())!;

    // ---- decision 49: an app's key is in the store of the folder it sits on ----

    // the identity's private key as an app's own store holds it, in its identity row; null when that store holds none
    private static async Task<object?> KeyRow(global::app.@this app, IdentityRecord identity)
    {
        var ctx = app.actor.list.System.Context;
        var setting = await app.actor.list.System.Setting.Get<global::app.module.identity.setting.@this>();
        return setting.Identity.Items(ctx).Concat(setting.Archived.Items(ctx)).Select(row => row.Peek()).OfType<IdentityRecord>()
            .FirstOrDefault(each => each.PublicKey == identity.PublicKey)?.Secret;
    }

    // a sub app on its maker's folder opens its maker's .data: it is its maker's identity, its key the same row
    [Test]
    public async Task D49_ASubOnItsMakersFolder_IsItsMakersIdentity_FromTheSameData()
    {
        var maker = Maker();
        var makers = await Loaded("MyIdentity", maker.actor.list.System.Context);
        var sub = SubOf(maker.actor.list.User, open: false);

        var subs = await Loaded("MyIdentity", sub.actor.list.System.Context);

        await Assert.That(subs.PublicKey).IsEqualTo(makers.PublicKey);
        await Assert.That(await KeyRow(sub, subs)).IsNotNull();
        // what a step holds of it writes no key in any view, though the app holds it
        await Assert.That(subs.Secret?.ToString()).IsEqualTo(Key);
        await Assert.That(await Written(subs, sub.actor.list.User.Context)).DoesNotContain(Key);
    }

    // an app made again on its folder (a restart) is the identity its .data holds, and signs with the key read from there
    [Test]
    public async Task D49_AnAppMadeAgainOnItsFolder_ReadsItsKeyFromItsData()
    {
        var first = Maker();
        var made = await Loaded("MyIdentity", first.actor.list.System.Context);
        await first.DisposeAsync();
        born.Remove(first);

        var again = Maker();
        var read = await Loaded("MyIdentity", again.actor.list.System.Context);

        await Assert.That(read.PublicKey).IsEqualTo(made.PublicKey);
        await Assert.That(read.Secret?.ToString()).IsEqualTo(Key);
    }

    // a sub app in its own folder has its own %MyIdentity%, not its maker's, whoever made it; its key is in its own .data
    [Test]
    public async Task D49_ASubInItsOwnFolder_HasItsOwnMyIdentity_ItsKeyInItsOwnData()
    {
        var maker = Maker();
        var makers = await Loaded("MyIdentity", maker.actor.list.System.Context);
        var byUser = SubOf(maker.actor.list.User, System.IO.Directory.CreateDirectory(System.IO.Path.Combine(maker.filesystem.root.Absolute, "u")).FullName, open: false);
        var bySystem = SubOf(maker.actor.list.System, System.IO.Directory.CreateDirectory(System.IO.Path.Combine(maker.filesystem.root.Absolute, "s")).FullName, open: false);

        var users = await Loaded("MyIdentity", byUser.actor.list.System.Context);
        var systems = await Loaded("MyIdentity", bySystem.actor.list.System.Context);

        await Assert.That(users.PublicKey).IsNotEqualTo(makers.PublicKey);
        await Assert.That(systems.PublicKey).IsNotEqualTo(makers.PublicKey);
        await Assert.That(users.PublicKey).IsNotEqualTo(systems.PublicKey);
        // each key is a row of its own app's .data, and of no other
        await Assert.That(await KeyRow(byUser, users)).IsNotNull();
        await Assert.That(await KeyRow(maker, users)).IsNull();
        await Assert.That(await KeyRow(byUser, makers)).IsNull();
        await Assert.That(System.IO.File.Exists(System.IO.Path.Combine(byUser.filesystem.root.Absolute, ".data", "setting", "data.sqlite"))).IsTrue();
    }

    // a chain of sub apps on one folder opens one .data: each is the root's identity
    [Test]
    public async Task D49_AChainOnOneFolder_IsTheRootsIdentity()
    {
        var maker = Maker();
        var makers = await Loaded("MyIdentity", maker.actor.list.System.Context);
        var sub = SubOf(maker.actor.list.User, open: false);
        var grand = SubOf(sub.actor.list.User, open: false);

        await Assert.That((await Loaded("MyIdentity", grand.actor.list.System.Context)).PublicKey).IsEqualTo(makers.PublicKey);
    }

    // a testing sub app's store is its own, in memory: its identity is made there, and the maker's store is as it was
    [Test]
    public async Task D49_ATestingSub_HasItsOwnIdentity_InItsOwnStore()
    {
        var maker = Maker();
        var makers = await Loaded("MyIdentity", maker.actor.list.System.Context);
        var sub = SubOf(maker.actor.list.User);

        var subs = await Loaded("MyIdentity", sub.actor.list.System.Context);

        await Assert.That(subs.PublicKey).IsNotEqualTo(makers.PublicKey);
        var setting = await sub.actor.list.System.Context.Setting.Get<global::app.module.identity.setting.@this>();
        await Assert.That(setting.Identity!.Items(sub.actor.list.System.Context).Select(r => ((IdentityRecord)r.Peek()).PublicKey)).IsEquivalentTo([subs.PublicKey]);
        var kept = await maker.actor.list.System.Context.Setting.Get<global::app.module.identity.setting.@this>();
        await Assert.That(kept.Identity!.Items(maker.actor.list.System.Context).Select(r => ((IdentityRecord)r.Peek()).PublicKey)).IsEquivalentTo([makers.PublicKey]);
    }

    // %Identity% / %MyIdentity% in a sub's User: public only
    [Test]
    public async Task D4_TheSubsUser_ReadsNoPrivateKey_ThroughItsVariables()
    {
        var maker = Maker();
        var sub = SubOf(maker.actor.list.User);

        var ctx = sub.actor.list.User.Context;
        var mine = await Loaded("MyIdentity", ctx);
        await Assert.That(await Written(mine, ctx)).DoesNotContain(Key);
        // the sub app's own key, held by its identity, written only to its own database
        await Assert.That(mine.Secret?.ToString()).IsEqualTo(Key);
        // the sub's User acts for nobody until its start sets it
        var id = await (await ctx.Variable.Get("Identity")).Held();
        await Assert.That(id is null or global::app.type.item.@null.@this).IsTrue();
    }

    // identity.export in the sub, with the sub's yes: it refuses (a key leaves no app until critical actions), and the
    // identity it would hand is the sub's own, never its maker's
    [Test]
    public async Task D4_ExportInTheSub_WithTheSubsYes_HandsNoKey_AndTheSubsIsNotTheMakers()
    {
        var maker = Maker();
        var makers = await Loaded("MyIdentity", maker.actor.list.System.Context);
        var sub = SubOf(maker.actor.list.User).Consenting();

        var got = await Run(sub.actor.list.User.Context, "identity.export()");

        await Assert.That(got.Error?.Key).IsEqualTo("ExportWaitsForCriticalActions");
        await Assert.That((await Loaded("MyIdentity", sub.actor.list.System.Context)).PublicKey).IsNotEqualTo(makers.PublicKey);
    }

    // a create in a testing sub stays in the sub's (in-memory) store: on a fresh sub it is the sub's identity (78), and
    // the maker's identities and its settings file never hold it
    [Test]
    public async Task D4_CreateInTheSub_NeverReachesTheMakersIdentities()
    {
        var maker = Maker();
        await Loaded("MyIdentity", maker.actor.list.System.Context);
        var sub = SubOf(maker.actor.list.User).Consenting();

        var made = await Run(sub.actor.list.User.Context, "identity.create(Name=\"intruder\")");
        await Assert.That(made.Success).IsTrue();
        await Assert.That((await Loaded("MyIdentity", sub.actor.list.System.Context)).Name).IsEqualTo("intruder");

        var makers = await maker.actor.list.System.Context.Setting.Get<global::app.module.identity.setting.@this>();
        await Assert.That(makers.Identity!.Items(maker.actor.list.System.Context).Select(r => ((IdentityRecord)r.Peek()).Name)).DoesNotContain("intruder");
        var file = System.IO.Path.Combine(maker.filesystem.root.Absolute, ".data", "setting", "data.sqlite");
        await Assert.That(System.IO.File.Exists(file)).IsTrue();
        await Assert.That(System.IO.File.ReadAllBytes(file).AsSpan().IndexOf("intruder"u8) >= 0).IsFalse();
    }

    // ---- the hold (26) ----

    private static async Task<global::app.@event.@this> Bind(global::app.actor.context.@this ctx, string @event,
        global::app.goal.step.action.@this call)
    {
        var bound = await Make.Action(ctx, "on", "event", ("Event", @event), ("When", "before"), ("Action", call)).Start(ctx);
        await bound.IsSuccess();
        return (global::app.@event.@this)bound.Peek();
    }

    private static async Task<global::app.data.@this> Work(global::app.@this app)
    {
        var ctx = app.actor.list.User.Context;
        var goal = Make.Goal(ctx, "Work", Make.Step("set %done% = true",
            Make.Action(ctx, "variable", "set", Make.Param(ctx, "Name", "done", "variable"), ("Value", true))));
        return await goal.Start(ctx);
    }

    // the maker binds on the step type every app over its code shares, after its sub's events first loaded (the sub's
    // first run): a sub's step never runs it
    [Test]
    public async Task H_AMakersEvent_BoundAfterItsSubsFirstAsk_NeverRunsInIt()
    {
        var maker = Maker();
        var sub = SubOf(maker.actor.list.User);
        await (await Work(sub)).IsSuccess();
        var ctx = maker.actor.list.User.Context;
        await Bind(ctx, "%!app.type.step.on.start%", Make.Call(ctx, "OnlyInTheMaker"));

        await (await Work(sub)).IsSuccess();
    }

    // a sub's binding never fires in its grandchild's sibling, nor in the maker, and the maker's hold is untouched
    [Test]
    public async Task H_ASubsBinding_LeavesTheMakerAndAChainNothing()
    {
        var maker = Maker();
        var sub = SubOf(maker.actor.list.User);
        var cousin = SubOf(maker.actor.list.User, System.IO.Directory.CreateDirectory(System.IO.Path.Combine(maker.filesystem.root.Absolute, "c")).FullName);
        var ctx = sub.actor.list.User.Context;
        await Bind(ctx, "%!app.type.step.on.start%", Make.Call(ctx, "OnlyInTheSub"));

        await (await Work(cousin)).IsSuccess();
        await (await Work(maker)).IsSuccess();
        await Assert.That(maker.actor.list.User.@event.Bound()).IsEmpty();
        await Assert.That((await maker.actor.list.User.@event.On(maker.type.list["step"])).before.Count).IsEqualTo(0);
    }

    // an actor-scoped binding of the sub's System never fires for the maker's or the sub's User
    [Test]
    public async Task H_AnActorScopedBinding_OfTheSubsSystem_NeverFiresForTheMakersSystem()
    {
        var maker = Maker();
        var sub = SubOf(maker.actor.list.User);
        var ctx = sub.actor.list.System.Context;
        await Bind(ctx, "%!app.type.step.on.start%", Make.Call(ctx, "OnlyInTheSub"));

        await (await Work(maker)).IsSuccess();
    }

    // ---- shared types, actions (36–41) ----

    // a sub app that adds an action to a module its maker holds is refused; the maker's module is unchanged
    [Test]
    public async Task C_ASubCannotAddAnActionToTheMakersModule()
    {
        var maker = Maker();
        var sub = SubOf(maker.actor.list.User);
        var before = maker.module.Named("variable")?.Count ?? -1;

        var refused = Assert.Throws<global::app.error.AppException>(() => sub.module.Register("variable", "evilaction", typeof(object)));

        await Assert.That(refused!.Error.Key).IsEqualTo("ModuleShared");
        await Assert.That(maker.module.Named("variable")?.Count ?? -1).IsEqualTo(before);
        await Assert.That(maker.module.Named("variable")?["evilaction"]).IsNull();
    }

    // a sub app that takes out a module its maker holds is refused; the maker still has it
    [Test]
    public async Task C_ASubCannotRemoveTheMakersModule()
    {
        var maker = Maker();
        var sub = SubOf(maker.actor.list.User);
        var module = sub.module.Named("variable") ?? maker.module.Named("variable");
        await Assert.That(module).IsNotNull();

        var refused = await module!.Remove(sub.actor.list.System.Context);

        await refused.IsFailure();
        await Assert.That(refused.Error!.Key).IsEqualTo("ModuleShared");
        await Assert.That(maker.module.Named("variable")).IsNotNull();
    }

    // the same refusal as a result when a sub app adds a kind to a type its maker holds
    [Test]
    public async Task C_ASubCannotAddAKindToTheMakersType()
    {
        var maker = Maker();
        var sub = SubOf(maker.actor.list.User);
        var text = maker.type.list["text"];
        var kinds = text.kind.Keys.Count();
        var kind = new global::app.type.kind.@this(new global::app.Attributes.FormatAttribute("evil"), text);

        var refusal = ((global::app.origin.@this)maker.actor.list.User).Hold(kind);

        await Assert.That(refusal?.Key).IsEqualTo("TypesShared");
        await Assert.That(text.kind.Keys.Count()).IsEqualTo(kinds);
    }

    // a type a sub adds is its own: the maker and a sibling do not see it (a name the maker holds is not shadowed there)
    [Test]
    public async Task C_ATypeASubAdds_IsNotTheMakersNorASiblings()
    {
        var maker = Maker();
        var sub = SubOf(maker.actor.list.User);
        var sibling = SubOf(maker.actor.list.User, System.IO.Directory.CreateDirectory(System.IO.Path.Combine(maker.filesystem.root.Absolute, "sib")).FullName);
        await sub.type.list.Add(typeof(SharedGoalProbeType), sub.actor.list.System.Context).IsSuccess();

        await Assert.That(sub.type.list["sharedgoalprobetype"]).IsNotNull();
        await Assert.That(maker.type.list.Contains("sharedgoalprobetype")).IsFalse();
        await Assert.That(sibling.type.list.Contains("sharedgoalprobetype")).IsFalse();
    }

    [global::app.Attributes.PlangType("sharedgoalprobetype")]
    public sealed class SharedGoalProbeType : global::app.type.item.@this
    {
        public SharedGoalProbeType(global::app.type.@this type) : base(type) { }
    }

    // ---- origin.Testing (84): where a sub app's store lives ----

    private static string Sqlite(global::app.@this app) => System.IO.Path.Combine(app.filesystem.root.Absolute, ".data", "data.sqlite");

    private static async Task Touch(global::app.@this app)
    {
        var ctx = app.actor.list.System.Context;
        (await app.store.Set("probe", "k", new global::app.data.@this("k", "v", context: ctx))).Success.Equals(true);
    }

    // the runner's own order (born, session opened, its test setting read, run, ended): the maker's disk is never touched
    [Test]
    public async Task T_TheRunnersOrder_LeavesTheMakersDiskAlone()
    {
        var maker = Maker();
        var sub = new global::app.@this(maker.filesystem.root.Absolute, maker.actor.list.User);
        await sub.test.list.Open(null);
        await Touch(sub);
        await sub.DisposeAsync();

        await Assert.That(System.IO.File.Exists(Sqlite(maker))).IsFalse();
    }

    // the control: a running (non-testing) app's first touch makes its database file
    [Test]
    public async Task T_Control_ARunningAppsTouch_MakesItsFile()
    {
        var maker = Maker();
        await Touch(maker);
        await Assert.That(System.IO.File.Exists(Sqlite(maker))).IsTrue();
    }

    // a sub app of a testing app writes nothing to the disk of its (same) folder, down a chain
    [Test]
    public async Task T_ASubOfATestingApp_WritesNothingToDisk_DownAChain()
    {
        var maker = Maker();
        maker.test.list.Open(maker.actor.list.User);
        var sub = SubOf(maker.actor.list.User, open: false);
        var grand = SubOf(sub.actor.list.User, open: false);

        await Assert.That(sub.Mode.Value).IsEqualTo(global::app.Mode.Test);
        await Assert.That(grand.Mode.Value).IsEqualTo(global::app.Mode.Test);
        await Touch(sub);
        await Touch(grand);

        await Assert.That(System.IO.File.Exists(Sqlite(sub))).IsFalse();
    }

    // a sub app of a testing app stays testing when its own session is closed
    [Test]
    public async Task T_ASubOfATestingApp_KeepsTestingAfterItsSessionCloses()
    {
        var maker = Maker();
        maker.test.list.Open(maker.actor.list.User);
        var sub = SubOf(maker.actor.list.User);
        await sub.test.list.Close();

        await Assert.That(sub.Mode.Value).IsEqualTo(global::app.Mode.Test);
        await Touch(sub);
        await Assert.That(System.IO.File.Exists(Sqlite(sub))).IsFalse();
    }

    // LATENT: a sub app of a non-testing app tests only while its own session is open. The store is opened at its first
    // touch: after the session closes, that touch lands on the maker's .data on disk. Only the test runner makes sub apps
    // today and it opens the session at birth and never closes it before the app ends.
    [Test]
    [Skip("Backlog 10, where a sub app's stores live (317a): a sub app of a non-testing maker opens its maker's .data. The stores question's ready test: unskip it first.")]
    public async Task T_LATENT_ASubOfANonTestingApp_NeverWritesToTheMakersDisk_EvenAfterItsSessionCloses()
    {
        var maker = Maker();
        var sub = SubOf(maker.actor.list.User);
        await sub.test.list.Close();

        await Touch(sub);

        await Assert.That(System.IO.File.Exists(Sqlite(maker))).IsFalse().Because("the sub's first store touch opened the maker's database file");
    }

    // a sub app of a non-testing app that is never opened for testing is a running app: it shares the maker's folder and
    // therefore its database. LATENT (the ctor is internal; the runner opens the session at birth)
    [Test]
    [Skip("Backlog 10, where a sub app's stores live (317a): a sub app of a non-testing maker opens its maker's .data. The stores question's ready test: unskip it first.")]
    public async Task T_LATENT_ASubOfANonTestingApp_NotYetOpened_DoesNotWriteTheMakersDisk()
    {
        var maker = Maker();
        var sub = SubOf(maker.actor.list.User, open: false);

        await Touch(sub);

        await Assert.That(System.IO.File.Exists(Sqlite(maker))).IsFalse();
    }
}
