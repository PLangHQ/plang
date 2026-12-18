using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using IdentityRecord = global::app.module.identity.Identity;

namespace PLang.Tests.Runtime.App.IdentityLeak;

/// Security (item-doors, K): a user step can get an identity through the identity actions (export, get, list). The
/// private key is [Sensitive, Store]: hidden in the Out and Debug views, kept in the Store view. A step that
/// writes what it got through a Store-view sink (a .pr file, a snapshot) must not carry the key out. Each test
/// asserts the SAFE behaviour: red where the key crosses.
public class IdentityPrivateKeyLeakTests : System.IAsyncDisposable
{
    // TestSigning's key mock hands every generated pair this private key
    private const string Key = "test-private-key";

    private readonly string root;
    private readonly global::app.@this app;

    public IdentityPrivateKeyLeakTests()
    {
        root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-sec-k-" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(root);
        app = new global::app.@this(root).TestSigning();
    }
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await app.DisposeAsync();

    private global::app.actor.context.@this User => app.actor.list.User.Context;

    // A user step's own action, as a step runs it
    private async Task<global::app.data.@this> Run(string formal)
    {
        var action = await User.Action(formal);
        return await action.Start(User);
    }

    // identity.export on an app whose default identity is made first (identity.get asks nothing): an app gives out
    // only an identity it holds
    private async Task<global::app.data.@this> Export()
    {
        await Run("identity.get()");
        return await Run("identity.export()");
    }

    // ---- what the action hands the step ----

    // export waits for critical actions: refused, whatever the actor would answer
    [Test]
    public async Task Export_WithoutTheActorsYes_IsRefused()
    {
        var got = await Export();
        await Assert.That(got.Success).IsFalse();
        await Assert.That(got.Error!.Key).IsEqualTo("ExportWaitsForCriticalActions");
    }

    // an actor that would say "always" is never handed the key
    [Test]
    public async Task Export_Refuses_UntilCriticalActions()
    {
        app.actor.list.User.Channel.Register(new Asking(app.actor.list.User.Channel, User, "a"));
        var got = await Export();
        await Assert.That(got.Error?.Key).IsEqualTo("ExportWaitsForCriticalActions");
        await Assert.That(got.Success).IsFalse();
    }

    // the refusal is no "no": the actor is never asked
    [Test]
    public async Task TheExportQuestion_IsNeverAsked()
    {
        var asking = new Asking(app.actor.list.User.Channel, User, "a");
        app.actor.list.User.Channel.Register(asking);
        await Export();
        await Assert.That(asking.Count).IsEqualTo(0);
    }

    // a change to the app's identities asks the actor: without its yes it is refused, nothing made
    [Test]
    public async Task Create_WithoutTheActorsYes_IsRefused()
    {
        var made = await Run("identity.create(Name=\"mine\")");
        await Assert.That(made.Success).IsFalse();
        await Assert.That(made.Error!.Key).IsEqualTo("PermissionDenied");
    }

    // %MyIdentity% is the app's identity as a step may hold it: written in Out, Snapshot and Debug it holds no private
    // key; only plang's databases (the store view) keep it
    [Test]
    public async Task MyIdentity_HoldsNoPrivateKey()
    {
        var mine = await User.Variable.Get("MyIdentity");
        await Assert.That((await app.Identity()).Secret?.ToString()).IsEqualTo(Key);
        foreach (var view in new[] { global::app.View.Out, global::app.View.Snapshot, global::app.View.Debug })
        {
            using var stream = new System.IO.MemoryStream();
            await (await User.App.type.list.Plang.Encode(stream, mine, User, view)).IsSuccess();
            await Assert.That(System.Text.Encoding.UTF8.GetString(stream.ToArray())).DoesNotContain(Key);
        }
        using var stored = new System.IO.MemoryStream();
        await (await User.App.type.list.Plang.Encode(stored, mine, User, global::app.View.Store)).IsSuccess();
        await Assert.That(System.Text.Encoding.UTF8.GetString(stored.ToArray())).Contains(Key);
    }

    // A .pr keeps a step's variables as written: a value saved to one is its variable's name, never what it holds
    // (a key included). Each guard asserts the file is the name alone.

    // `save %MyIdentity% to me.pr` writes the variable's name
    [Test]
    public async Task MyIdentity_SavedToAPrFile_IsTheVariablesName()
    {
        await Assert.That((await app.Identity()).Secret?.ToString()).IsEqualTo(Key);
        var saved = await (await User.Action("file.save(Path=\"/me.pr\", Value=%MyIdentity%)")).Start(User);
        await Assert.That(saved.Success).IsTrue();
        await Assert.That(Written("me.pr")).IsEqualTo("\"%MyIdentity%\"");
    }

    // a .pr's content, without the line end it closes with
    private string Written(string file) => System.IO.File.ReadAllText(System.IO.Path.Combine(root, file)).TrimEnd();

    // the llm setting, holding an api key, saved to a .pr is its variable's name
    [Test]
    public async Task TheLlmSetting_SavedToAPrFile_IsTheVariablesName()
    {
        const string secret = "llm-api-key-never-in-a-pr";
        var setting = (global::app.module.llm.setting.@this)(await User.Setting.Get<global::app.module.llm.setting.@this>()).Copy();
        setting.Key = new global::app.type.item.text.@this(secret, app.type.list[typeof(global::app.type.item.text.@this)]);
        await User.Variable.Set("llm", setting);
        var saved = await (await User.Action("file.save(Path=\"/llm.pr\", Value=%llm%)")).Start(User);
        await Assert.That(saved.Success).IsTrue();
        await Assert.That(Written("llm.pr")).IsEqualTo("\"%llm%\"");
    }

    // %MyIdentity% added to a list, the list saved to a .pr: the variable's name
    [Test]
    public async Task AListHoldingMyIdentity_SavedToAPrFile_IsTheVariablesName()
    {
        await (await Run("list.add(ListName=%l%, Value=%MyIdentity%)")).IsSuccess();
        var saved = await (await User.Action("file.save(Path=\"/l.pr\", Value=%l%)")).Start(User);
        await Assert.That(saved.Success).IsTrue();
        await Assert.That(Written("l.pr")).IsEqualTo("\"%l%\"");
    }

    // An input that answers whatever it is asked with one answer, counting the asks.
    private sealed class Asking : global::app.channel.@this
    {
        private readonly global::app.actor.context.@this _ctx;
        private readonly string _answer;
        public int Count { get; private set; }
        public Asking(global::app.channel.list.@this channels, global::app.actor.context.@this ctx, string answer) : base(channels) { _ctx = ctx; _answer = answer; Name = "input"; Direction = global::app.channel.ChannelDirection.Bidirectional; }
        public override Task<global::app.data.@this> Write(global::app.data.@this data, CancellationToken ct = default) => Task.FromResult(_ctx.Ok());
        public override Task<global::app.data.@this> Read(CancellationToken ct = default) => Task.FromResult(_ctx.Ok((object?)null));
        public override Task<global::app.data.@this> Ask(global::app.module.output.ask action, CancellationToken ct = default)
        {
            Count++;
            return Task.FromResult(action.Context.Ok(_answer));
        }
    }

    [Test]
    public async Task Get_DoesNotHandTheStepThePrivateKey()
    {
        var got = await Run("identity.get()");
        await Assert.That(got.Success).IsTrue();
        await Assert.That((await got.Value())?.ToString()).DoesNotContain(Key);
    }

    [Test]
    public async Task List_DoesNotHandTheStepAnyPrivateKey()
    {
        await Run("identity.get()");      // the default is made
        var got = await Run("identity.list()");
        await Assert.That(got.Success).IsTrue();
        var keys = new List<string>();
        foreach (var each in ((global::app.type.item.list.@this<IdentityRecord>)(await got.Value())!).Items(User))
            keys.Add(((IdentityRecord)(await each.Value())!).ToString());
        await Assert.That(keys.Any(k => k == Key)).IsFalse();
    }

    // ---- Store-view sinks a step can reach with what it got ----

    // an exported identity saved to a .pr is its variable's name
    [Test]
    public async Task ExportedIdentity_SavedToAPrFile_IsTheVariablesName()
    {
        var got = await Export();
        await User.Variable.Set("id", await got.Value());
        var saved = await (await User.Action("file.save(Path=\"/out.pr\", Value=%id%)")).Start(User);
        await Assert.That(saved.Success).IsTrue();
        await Assert.That(Written("out.pr")).IsEqualTo("\"%id%\"");
    }

    // an identity got by `identity.get` saved to a .pr is its variable's name
    [Test]
    public async Task GotIdentity_SavedToAPrFile_IsTheVariablesName()
    {
        var got = await Run("identity.get()");
        await User.Variable.Set("id", await got.Value());
        var saved = await (await User.Action("file.save(Path=\"/out.pr\", Value=%id%)")).Start(User);
        await Assert.That(saved.Success).IsTrue();
        await Assert.That(Written("out.pr")).IsEqualTo("\"%id%\"");
    }

    [Test]
    public async Task ExportedIdentity_InASnapshotsWire_DoesNotCarryThePrivateKey()
    {
        var got = await Export();
        await User.Variable.Set("id", await got.Value());
        var wire = await app.Snapshot(User).Saved().Text(User);
        await Assert.That(wire.Contains(Key)).IsFalse();
    }

    [Test]
    public async Task GotIdentity_InASnapshotsWire_DoesNotCarryThePrivateKey()
    {
        var got = await Run("identity.get()");
        await User.Variable.Set("id", await got.Value());
        var wire = await app.Snapshot(User).Saved().Text(User);
        await Assert.That(wire.Contains(Key)).IsFalse();
    }
}
