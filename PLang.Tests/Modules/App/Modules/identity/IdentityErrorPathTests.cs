using System.Reflection;
using app.actor.context;
using app.module.setting;
using app.error;
using app.type.item.variable;
using app.module.identity;
using PLangEngine = global::app.@this;

namespace PLang.Tests.App.Modules.identity;

/// <summary>
/// Tests for identity module error paths:
/// - GetOrCreateDefaultAsync promote/auto-create save failures (via Get action)
/// - Handler catch blocks (export.cs, get.cs, Identity.cs)
/// - Handler save/remove failures (create, setDefault, rename, archive, unarchive)
/// - LoadAllAsync when DataSource.GetAll fails (via GetAll action)
/// - Deserialize with unrecognized value types (via Get action)
/// </summary>
public class IdentityErrorPathTests
{
    private string _tempDir = null!;
    private PLangEngine _app = null!;

    [Before(Test)]
    public void Setup()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_test_iderr_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_tempDir);
        _app = new global::app.@this(_tempDir).TestSigning().Consenting();
    }

    [After(Test)]
    public void Cleanup()
    {
        try
        {
            _app.DisposeAsync().AsTask().GetAwaiter().GetResult();
            if (System.IO.Directory.Exists(_tempDir))
                System.IO.Directory.Delete(_tempDir, true);
        }
        catch { /* best effort cleanup */ }
    }

    private global::app.actor.context.@this Ctx => _app.actor.list.System.Context;

    // --- GetOrCreateDefaultAsync: auto-create save failure (via Get action) ---

    [Test]
    public async Task GetOrCreateDefault_AutoCreateSaveFails_ReturnsError()
    {
        // No identities exist → auto-create path → save fails
        SwapDataSource(_app, new FailingSaveDataSource(
            SettingsStore(_app)));

        var getHandler = new global::app.module.identity.Get(Ctx) { Name = null };
        await getHandler.Attach(null, Ctx);
        var result = await getHandler.Start();
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("IOError");
    }

    // --- Handler catch blocks for save failures ---

    [Test]
    public async Task Get_NullName_SaveFails_ReturnsError()
    {
        // Swap to failing save — Get(null) calls GetOrCreateDefaultAsync which returns error
        SwapDataSource(_app, new FailingSaveDataSource(
            SettingsStore(_app)));

        var handler = new global::app.module.identity.Get(Ctx) { Name = null };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();

        await result.IsFailure();
        await Assert.That(result.Error).IsNotNull();
        await Assert.That(result.Error!.Key).IsEqualTo("IOError");
    }

    [Test]
    public async Task MyIdentity_FirstUse_SaveFails_IsTheSavesError()
    {
        // Swap to failing save before %MyIdentity% loads
        SwapDataSource(_app, new FailingSaveDataSource(
            SettingsStore(_app)));

        // %MyIdentity% asks the identity code at its use: a first use whose make can't be saved is the save's error,
        // never an identity nobody stored, and so is the next
        var context = _app.actor.list.User.Context;
        var first = await context.Variable.Get("MyIdentity");
        await first.Value();
        await Assert.That(first.Error?.Key).IsEqualTo("IOError");
        var next = await context.Variable.Get("MyIdentity");
        await next.Value();
        await Assert.That(next.Error?.Key).IsEqualTo("IOError");
    }

    // a %MyIdentity% read that failed (its first save failed) doesn't stay failed: the next read, once the identity code
    // can answer, is the identity
    [Test]
    public async Task MyIdentity_AFailedRead_DoesNotStayFailed_TheNextReadIsTheIdentity()
    {
        var store = SettingsStore(_app);
        SwapDataSource(_app, new FailingSaveDataSource(store));
        var context = _app.actor.list.User.Context;

        var failed = await context.Variable.Get("MyIdentity");
        await failed.Value();
        await Assert.That(failed.Error?.Key).IsEqualTo("IOError");

        SwapDataSource(_app, store);
        var read = await context.Variable.Get("MyIdentity");
        var identity = await read.Value();
        await read.IsSuccess();
        await Assert.That(identity).IsTypeOf<global::app.module.identity.Identity>();
        await Assert.That(((global::app.module.identity.Identity)identity!).PublicKey).IsEqualTo((await _app.Identity()).PublicKey);
    }

    // a hang is a failure, not a stalled run
    private static readonly TimeSpan Hang = TimeSpan.FromSeconds(10);

    // a fresh app whose first save fails doesn't hang: the error comes back whole, the rows in memory are as before, and
    // the next ask makes and saves one identity, the one %MyIdentity% answers
    [Test]
    public async Task AFreshApp_FirstSaveFails_DoesNotHang_TheErrorIsWhole_TheRowsAreAsBefore_AndTheNextAskSavesOne()
    {
        var store = SettingsStore(_app);
        SwapDataSource(_app, new FailingSaveDataSource(store));
        var context = _app.actor.list.User.Context;
        var (code, _) = _app.Code.Get<global::app.module.identity.code.IIdentity>();

        var failed = await code!.Default(Ctx).WaitAsync(Hang);

        await Assert.That(failed.Error?.Key).IsEqualTo("IOError");
        await Assert.That(failed.Error?.Message).Contains("Simulated save failure");
        // the rows in memory are as before the make: no identity nobody stored
        var setting = await Ctx.Setting.Get<global::app.module.identity.setting.@this>();
        await Assert.That(setting.Identity.CountRaw).IsEqualTo(0);

        SwapDataSource(_app, store);
        var made = await code.Default(Ctx).WaitAsync(Hang);
        await made.IsSuccess();
        var identity = (global::app.module.identity.Identity)made.Peek()!;
        var saved = await Ctx.Setting.Get<global::app.module.identity.setting.@this>();
        await Assert.That(saved.Identity!.Items(Ctx).Select(r => ((global::app.module.identity.Identity)r.Peek()).PublicKey))
            .IsEquivalentTo([identity.PublicKey]);
        await Assert.That(((global::app.module.identity.Identity)(await context.Variable.Get("MyIdentity")).Peek()!).PublicKey).IsEqualTo(identity.PublicKey);
    }

    // two first asks at once on a fresh app (%MyIdentity%'s value and the identity code's default) make one identity,
    // and neither hangs
    [Test]
    public async Task AFreshApp_TwoParallelFirstAsks_MakeOneIdentity_AndDoNotHang()
    {
        var context = _app.actor.list.User.Context;
        var (code, _) = _app.Code.Get<global::app.module.identity.code.IIdentity>();

        var pointing = _app.actor.list.System.Identity(context);
        var asking = code!.Default(Ctx);
        await Task.WhenAll(pointing, asking).WaitAsync(Hang);

        var answered = (global::app.module.identity.Identity)(await (await asking).Value())!;
        await Assert.That(((global::app.module.identity.Identity)(await pointing).Peek()!).PublicKey).IsEqualTo(answered.PublicKey);
        var setting = await Ctx.Setting.Get<global::app.module.identity.setting.@this>();
        await Assert.That(setting.Identity!.Count).IsEqualTo(1);
    }

    // the identity row is signed by its own first identity, as it is saved; any other settings row by the app's identity
    [Test]
    public async Task TheIdentityRow_IsSignedByItsOwnFirstIdentity_AnyOtherRowByTheApps()
    {
        var recording = new RecordingDataSource(SettingsStore(_app));
        SwapDataSource(_app, recording);
        await Main();
        var main = await _app.Identity();
        var create = new Create(Ctx) { Name = (global::app.type.item.text.@this)"next", Default = (global::app.type.item.@bool.@this)true };
        await create.Attach(null, Ctx);
        var next = (Identity)(await (await create.Start()).Value())!;

        // the identities' row naming next first is signed by next, not by main, the app's identity before it saved
        var system = _app.actor.list.System;
        var identities = recording.Written[system.Row((await system.Setting.Get<global::app.module.identity.setting.@this>()).Path)];
        await Assert.That(identities.Signature!.Identity.ToString()).IsEqualTo(next.PublicKey);
        await Assert.That(identities.Signature!.Identity.ToString()).IsNotEqualTo(main.PublicKey);
        // any other row is signed by the app's identity: now next
        var signing = await system.Setting.Get<global::app.module.signing.setting.@this>();
        await (await system.Setting.Save(signing.Copy())).IsSuccess();
        var other = recording.Written[system.Row(signing.Path)];
        await Assert.That(other.Signature!.Identity.ToString()).IsEqualTo(next.PublicKey);
    }

    // a change that leaves the identities as they are is as asked already: it answers the identity and writes no row
    [Test]
    public async Task AChangeAsAskedAlready_WritesNoRow()
    {
        await Main();
        foreach (var name in new[] { "other", "gone" })
        {
            var create = new Create(Ctx) { Name = (global::app.type.item.text.@this)name };
            await create.Attach(null, Ctx);
            await (await create.Start()).IsSuccess();
        }
        var archive = new Archive(Ctx) { Name = (global::app.type.item.text.@this)"gone" };
        await archive.Attach(null, Ctx);
        await (await archive.Start()).IsSuccess();

        var recording = new RecordingDataSource(SettingsStore(_app));
        SwapDataSource(_app, recording);
        var again = new Archive(Ctx) { Name = (global::app.type.item.text.@this)"gone" };
        var back = new Unarchive(Ctx) { Name = (global::app.type.item.text.@this)"other" };
        var first = new SetDefault(Ctx) { Name = (global::app.type.item.text.@this)"main" };
        await again.Attach(null, Ctx);
        await back.Attach(null, Ctx);
        await first.Attach(null, Ctx);
        await (await again.Start()).IsSuccess();
        await (await back.Start()).IsSuccess();
        await (await first.Start()).IsSuccess();

        await Assert.That(recording.Written.Count).IsEqualTo(0);
    }

    // on a fresh app, identity.create makes the first identity, and the identity row it saves is signed by that identity
    [Test]
    public async Task AFreshApp_CreateMakesTheFirstIdentity_ItsRowSignedByIt()
    {
        var recording = new RecordingDataSource(SettingsStore(_app));
        SwapDataSource(_app, recording);
        var create = new Create(Ctx) { Name = (global::app.type.item.text.@this)"first" };
        await create.Attach(null, Ctx);
        var made = await create.Start();
        await made.IsSuccess();
        var first = (Identity)(await made.Value())!;

        var system = _app.actor.list.System;
        var setting = await system.Setting.Get<global::app.module.identity.setting.@this>();
        await Assert.That(setting.Identity!.Count).IsEqualTo(1).Because("the first identity, made by create, is the only one");
        await Assert.That((await _app.Identity()).PublicKey).IsEqualTo(first.PublicKey).Because("the first identity is the default");
        var identities = recording.Written[system.Row(setting.Path)];
        await Assert.That(identities.Signature!.Identity.ToString()).IsEqualTo(first.PublicKey);
    }

    // making an identity is one row: the identity row holds it with its key, and a failed save leaves no identity and no
    // key behind
    [Test]
    public async Task MakingAnIdentity_IsOneRow_AFailedSaveLeavesNoIdentityAndNoKey()
    {
        await Main();
        var recording = new RecordingDataSource(SettingsStore(_app));
        SwapDataSource(_app, recording);
        var create = new Create(Ctx) { Name = (global::app.type.item.text.@this)"next" };
        await create.Attach(null, Ctx);
        var next = (Identity)(await (await create.Start()).Value())!;
        // one row written, the identities', holding next with its key
        await Assert.That(recording.Written.Keys).IsEquivalentTo([_app.actor.list.System.Row((await Ctx.Setting.Get<global::app.module.identity.setting.@this>()).Path)]);
        var stored = (await Ctx.Setting.Get<global::app.module.identity.setting.@this>()).Identity.Items(Ctx)
            .Select(r => (Identity)r.Peek()!).Single(i => i.Name == "next");
        await Assert.That(stored.Secret?.ToString()).IsEqualTo(next.Secret!.ToString());

        SwapDataSource(_app, new FailingSaveDataSource(recording));
        var failing = new Create(Ctx) { Name = (global::app.type.item.text.@this)"never" };
        await failing.Attach(null, Ctx);
        await Assert.That((await failing.Start()).Error?.Key).IsEqualTo("IOError");
        var after = await Ctx.Setting.Get<global::app.module.identity.setting.@this>();
        await Assert.That(after.Identity.Items(Ctx).Concat(after.Archived.Items(Ctx)).Select(r => ((Identity)r.Peek()!).Name))
            .DoesNotContain("never");
    }

    // a failed create, archive, set default or rename leaves %MyIdentity% and the app's identities as they were
    [Test]
    public async Task AFailedChange_LeavesMyIdentityAndTheIdentitiesAsTheyWere()
    {
        await Main();
        var other = new Create(Ctx) { Name = (global::app.type.item.text.@this)"other" };
        await other.Attach(null, Ctx);
        await (await other.Start()).IsSuccess();
        var context = _app.actor.list.User.Context;
        async Task<string> Mine() => (await (await context.Variable.Get("MyIdentity")).Get("publicKey"))!.Peek()!.ToString()!;
        async Task<string> Names()
        {
            var setting = await Ctx.Setting.Get<global::app.module.identity.setting.@this>();
            return string.Join(",", setting.Identity.Items(Ctx).Select(r => ((Identity)r.Peek()!).Name))
                + "|" + string.Join(",", setting.Archived.Items(Ctx).Select(r => ((Identity)r.Peek()!).Name));
        }
        var mine = await Mine();
        var names = await Names();
        await Assert.That(names).IsEqualTo("main,other|");

        SwapDataSource(_app, new FailingSaveDataSource(SettingsStore(_app)));
        global::app.module.ICodeGenerated[] changes =
        [
            new Create(Ctx) { Name = (global::app.type.item.text.@this)"new", Default = (global::app.type.item.@bool.@this)true },
            new Archive(Ctx) { Name = (global::app.type.item.text.@this)"other" },
            new SetDefault(Ctx) { Name = (global::app.type.item.text.@this)"other" },
            new Rename(Ctx) { Name = (global::app.type.item.text.@this)"main", NewName = (global::app.type.item.text.@this)"renamed" },
        ];
        foreach (var change in changes)
        {
            await change.Attach(null, Ctx);
            var failed = await change.Start();
            await Assert.That(failed.Error?.Key).IsEqualTo("IOError");
            await Assert.That(await Mine()).IsEqualTo(mine);
            await Assert.That(await Names()).IsEqualTo(names);
        }
    }

    // the app already holds its identity, "main": the first identity is the default, so what a test creates after it
    // is not
    private async Task Main()
    {
        var create = new Create(Ctx) { Name = (global::app.type.item.text.@this)"main" };
        await create.Attach(null, Ctx);
        await (await create.Start()).IsSuccess();
    }

    // --- Handler save/remove failure paths ---

    [Test]
    public async Task Create_ClearDefaultSaveFails_ReturnsError()
    {
        // Create an existing default identity
        var h = new Create(Ctx) { Name = (global::app.type.item.text.@this)"existing", Default = (global::app.type.item.@bool.@this)true };
        await h.Attach(null, Ctx);
        await h.Start();

        // Swap to failing save — clearing old default fails
        SwapDataSource(_app, new FailingSaveDataSource(
            SettingsStore(_app)));

        var handler = new Create(Ctx) { Name = (global::app.type.item.text.@this)"new", Default = (global::app.type.item.@bool.@this)true };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();

        await result.IsFailure();
        await Assert.That(result.Error).IsNotNull();
        await Assert.That(result.Error!.Key).IsEqualTo("IOError");
    }

    [Test]
    public async Task Create_SaveNewIdentityFails_ReturnsError()
    {
        // Swap to failing save — saving the new identity fails
        SwapDataSource(_app, new FailingSaveDataSource(
            SettingsStore(_app)));

        var handler = new Create(Ctx) { Name = (global::app.type.item.text.@this)"newid", Default = (global::app.type.item.@bool.@this)false };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();

        await result.IsFailure();
        await Assert.That(result.Error).IsNotNull();
        await Assert.That(result.Error!.Key).IsEqualTo("IOError");
    }

    [Test]
    public async Task SetDefault_ClearOldDefaultSaveFails_ReturnsError()
    {
        // Create two identities: one default, one not
        var h1 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"old", Default = (global::app.type.item.@bool.@this)true };
        await h1.Attach(null, Ctx);
        await (await h1.Start()).IsSuccess();
        var h2 = new Create(Ctx) { Name = (global::app.type.item.text.@this)"new", Default = (global::app.type.item.@bool.@this)false };
        await h2.Attach(null, Ctx);
        await (await h2.Start()).IsSuccess();

        // Swap to failing save — clearing old default fails
        SwapDataSource(_app, new FailingSaveDataSource(
            SettingsStore(_app)));

        var handler = new SetDefault(Ctx) { Name = (global::app.type.item.text.@this)"new" };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();

        await result.IsFailure();
        await Assert.That(result.Error).IsNotNull();
        await Assert.That(result.Error!.Key).IsEqualTo("IOError");
    }

    [Test]
    public async Task SetDefault_SaveNewDefaultFails_ReturnsError()
    {
        // Create a non-default identity beside the app's own
        await Main();
        var h = new Create(Ctx) { Name = (global::app.type.item.text.@this)"target", Default = (global::app.type.item.@bool.@this)false };
        await h.Attach(null, Ctx);
        await h.Start();

        // Swap to failing save — saving the new default fails
        SwapDataSource(_app, new FailingSaveDataSource(
            SettingsStore(_app)));

        var handler = new SetDefault(Ctx) { Name = (global::app.type.item.text.@this)"target" };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();

        await result.IsFailure();
        await Assert.That(result.Error).IsNotNull();
        await Assert.That(result.Error!.Key).IsEqualTo("IOError");
    }

    [Test]
    public async Task Rename_SaveNewNameFails_ReturnsError()
    {
        var h = new Create(Ctx) { Name = (global::app.type.item.text.@this)"oldname", Default = (global::app.type.item.@bool.@this)false };
        await h.Attach(null, Ctx);
        await h.Start();

        // Swap to failing save — saving with new name fails
        SwapDataSource(_app, new FailingSaveDataSource(
            SettingsStore(_app)));

        var handler = new Rename(Ctx) { Name = (global::app.type.item.text.@this)"oldname", NewName = (global::app.type.item.text.@this)"newname" };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();

        await result.IsFailure();
        await Assert.That(result.Error).IsNotNull();
        await Assert.That(result.Error!.Key).IsEqualTo("IOError");
    }

    [Test]
    public async Task Archive_SaveFails_ReturnsError()
    {
        await Main();
        var h = new Create(Ctx) { Name = (global::app.type.item.text.@this)"toarchive", Default = (global::app.type.item.@bool.@this)false };
        await h.Attach(null, Ctx);
        await h.Start();

        // Swap to failing save
        SwapDataSource(_app, new FailingSaveDataSource(
            SettingsStore(_app)));

        var handler = new Archive(Ctx) { Name = (global::app.type.item.text.@this)"toarchive" };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();

        await result.IsFailure();
        await Assert.That(result.Error).IsNotNull();
        await Assert.That(result.Error!.Key).IsEqualTo("IOError");
    }

    [Test]
    public async Task Unarchive_SaveFails_ReturnsError()
    {
        // Create and archive an identity beside the app's own
        await Main();
        var h = new Create(Ctx) { Name = (global::app.type.item.text.@this)"tounarchive", Default = (global::app.type.item.@bool.@this)false };
        await h.Attach(null, Ctx);
        await h.Start();
        var archiveH = new Archive(Ctx) { Name = (global::app.type.item.text.@this)"tounarchive" };
        await archiveH.Attach(null, Ctx);
        await archiveH.Start();

        // Swap to failing save
        SwapDataSource(_app, new FailingSaveDataSource(
            SettingsStore(_app)));

        var handler = new Unarchive(Ctx) { Name = (global::app.type.item.text.@this)"tounarchive" };
        await handler.Attach(null, Ctx);
        var result = await handler.Start();

        await result.IsFailure();
        await Assert.That(result.Error).IsNotNull();
        await Assert.That(result.Error!.Key).IsEqualTo("IOError");
    }

    // --- LoadAllAsync when DataSource.GetAll fails (via GetAll action) ---

    [Test]
    public async Task GetAll_DataSourceFails_ReturnsError()
    {
        SwapDataSource(_app, new FailingGetAllDataSource(_app.actor.list.User.Context));

        var handler = new list(Ctx);
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await result.IsFailure();
        await Assert.That(result.Error).IsNotNull();
    }

    // --- Store-direct read of a corrupt entry ---

    [Test]
    public async Task StoreGet_NonIdentityEntry_DeclinesOnLift()
    {
        // A module author wanting the identity calls store.Get<Identity>(...).Value()
        // directly (the identity.Get action is a thin forwarder over this seam). The
        // store hands back a typed FACE with no processing; a corrupt entry (a raw
        // number, not an identity) surfaces its decline only when the developer LIFTS
        // it — never inside the store.
        var ds = _app.store;
        await ds.Set("identity", "weird", new Data("weird", 42, context: Ctx));

        var data   = await ds.Get<Identity>("identity", "weird");
        var loaded = await data.Value();

        await Assert.That((object?)loaded).IsNull();
        await Assert.That(data.Error!.Key).IsEqualTo("CreateItemDeclined");
    }

    [Test]
    public async Task GetAll_SkipsUndeserializableEntries()
    {
        var ds = _app.store;

        // Store a valid identity via Create action
        var create = new Create(Ctx) { Name = (global::app.type.item.text.@this)"valid", Default = (global::app.type.item.@bool.@this)true };
        await create.Attach(null, Ctx);
        await create.Start();

        // Store a non-identity value directly — not a dict, so it can't deserialize to an Identity
        await ds.Set("identity", "garbage", new Data("garbage", "just a string", context: Ctx));

        var handler = new list(Ctx);
        await handler.Attach(null, Ctx);
        var result = await handler.Start();
        await result.IsSuccess();

        var list = result.GetValue<List<Identity>>();
        // Only the valid identity is listed (beside the default its create made first); the corrupt entry is skipped,
        // not degraded to empty.
        await Assert.That(list!.Count(each => each.Name != "default")).IsEqualTo(1);
    }

    // --- Helpers ---

    /// <summary>
    /// Swaps the settings' store — an identity is saved as the system's identity setting, and the settings keep
    /// their own store, made by the root of the chain (the system's settings) — via reflection on its lazy field.
    /// </summary>
    private static void SwapDataSource(global::app.@this app, global::app.store.@this newDataSource)
        => SettingsStoreField().SetValue(app.actor.list.System.Setting, new Lazy<global::app.store.@this>(() => newDataSource));

    // The settings' store the system's settings made — what a failing store wraps.
    private static global::app.store.@this SettingsStore(global::app.@this app)
        => ((Lazy<global::app.store.@this>)SettingsStoreField().GetValue(app.actor.list.System.Setting)!).Value;

    private static FieldInfo SettingsStoreField()
        => typeof(global::app.actor.setting.@this).GetField("_store", BindingFlags.NonPublic | BindingFlags.Instance)!;

    /// <summary>A store that delegates all operations and keeps each row it is handed to write, by its key.</summary>
    private class RecordingDataSource : global::app.store.@this
    {
        private readonly global::app.store.@this _inner;
        public RecordingDataSource(global::app.store.@this inner) : base(inner.Type) => _inner = inner;
        protected override string Kind => "recording";
        public System.Collections.Concurrent.ConcurrentDictionary<string, Data> Written { get; } = new();

        public override Task<global::app.data.@this<T>> Get<T>(string table, string key) => _inner.Get<T>(table, key);
        public override Task<global::app.data.@this<global::app.type.item.list.@this>> GetAll<T>(string table) => _inner.GetAll<T>(table);
        public override Task<Data> Set(string table, string key, Data data)
        {
            Written[key] = data;
            return _inner.Set(table, key, data);
        }
        public override Task<Data> Remove(string table, string key) => _inner.Remove(table, key);
        public override Task<global::app.data.@this<global::app.type.item.@bool.@this>> Exists(string table, string key) => _inner.Exists(table, key);
        public override Task<global::app.data.@this<global::app.type.item.list.@this>> Tables() => _inner.Tables();
        public override void Dispose() { }
    }

    /// <summary>
    /// A store that delegates all operations except Set, which always fails.
    /// </summary>
    private class FailingSaveDataSource : global::app.store.@this
    {
        private readonly global::app.store.@this _inner;
        public FailingSaveDataSource(global::app.store.@this inner) : base(inner.Type) => _inner = inner;
        protected override string Kind => "failing";

        public override Task<global::app.data.@this<T>> Get<T>(string table, string key) => _inner.Get<T>(table, key);
        public override Task<global::app.data.@this<global::app.type.item.list.@this>> GetAll<T>(string table) => _inner.GetAll<T>(table);
        public override Task<Data> Set(string table, string key, Data data)
            => Task.FromResult(Data.FromError(
                new SettingsError("Simulated save failure", "IOError", 500)
                { TableName = table, KeyName = key }, data.Context));
        public override Task<Data> Remove(string table, string key) => _inner.Remove(table, key);
        public override Task<global::app.data.@this<global::app.type.item.@bool.@this>> Exists(string table, string key) => _inner.Exists(table, key);
        public override Task<global::app.data.@this<global::app.type.item.list.@this>> Tables() => _inner.Tables();
        public override void Dispose() { }
    }

    /// <summary>
    /// A store that delegates all operations except Remove, which always fails.
    /// </summary>
    private class FailingGetAllDataSource : global::app.store.@this
    {
        private readonly global::app.actor.context.@this _ctx;
        public FailingGetAllDataSource(global::app.actor.context.@this ctx)
            : base(ctx.App.type.list[new global::app.type.@this("store", "failing"), ctx]) => _ctx = ctx;
        protected override string Kind => "failing";
        public override Task<global::app.data.@this<T>> Get<T>(string table, string key)
            => Task.FromResult(global::app.data.@this<T>.FromError(new SettingsError("Simulated failure"), _ctx));
        public override Task<global::app.data.@this<global::app.type.item.list.@this>> GetAll<T>(string table)
            => Task.FromResult(global::app.data.@this<global::app.type.item.list.@this>.FromError(new SettingsError("Simulated GetAll failure"), _ctx));
        public override Task<Data> Set(string table, string key, Data data)
            => Task.FromResult(Data.FromError(new SettingsError("Simulated failure"), _ctx));
        public override Task<Data> Remove(string table, string key)
            => Task.FromResult(Data.FromError(new SettingsError("Simulated failure"), _ctx));
        public override Task<global::app.data.@this<global::app.type.item.@bool.@this>> Exists(string table, string key)
            => Task.FromResult(global::app.data.@this<global::app.type.item.@bool.@this>.FromError(new SettingsError("Simulated failure"), _ctx));
        public override Task<global::app.data.@this<global::app.type.item.list.@this>> Tables()
            => Task.FromResult(global::app.data.@this<global::app.type.item.list.@this>.FromError(new SettingsError("Simulated failure"), _ctx));
        public override void Dispose() { }
    }
}
