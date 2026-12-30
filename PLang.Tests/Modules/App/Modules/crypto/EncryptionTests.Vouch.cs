using Identity = global::app.module.identity.Identity;
using Verb = global::app.type.item.path.verb;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// A signature with plang's reserved word in it says whom a value was encrypted for, and vouches for nobody (decision
/// 55). Each place is asked with a signer it would otherwise take, so only the word differs: the control without it
/// passes.
/// </summary>
public partial class EncryptionTests
{
    private const string Reserved = "plang encryption for abc";

    // %name%, signed by signer as C# can and a sign step can't: with the word, or with what it asserts otherwise
    // (nothing, unless said)
    private async Task<global::app.data.@this> Vouched(Identity signer, global::app.data.@this data, bool word,
        global::app.View? view = null, string? otherwise = null)
    {
        var asserted = word ? Reserved : otherwise;
        var contracts = asserted != null
            ? new global::app.data.@this<global::app.type.item.list.@this>("Contracts",
                global::PLang.Tests.Shared.Make.List(new List<string> { asserted }, Ctx), context: Ctx)
            : null;
        var signed = await signer.Sign(data, view, null, contracts, Ctx);
        await Assert.That(signed.Success).IsTrue().Because($"{signed.Error?.Key}: {signed.Error?.Message}");
        return signed;
    }

    private async Task<Identity> Mine()
        => (Identity)(await (await _app.actor.list.System.Identity(_app.actor.list.System.Context)).Value())!;

    // Eve is on the trust list: her own signature over an encryption lets it through, hers with the word doesn't
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ATrustedSignersSignatureWithTheReservedWord_OpensNothing(bool word)
    {
        At(Eve);
        var eve = await Mine();
        At(Anna);
        var secret = await Secret();
        // Eve is the one who saves it: her signature is the one the file comes in under
        var file = await (await Vouched(eve, secret, word)).AsSigned();
        System.IO.File.WriteAllBytes(File("order.plang"), file);
        await NextRun();
        await Done($"variable.set(Name=%!crypto.setting.trust%, Value=[\"{eve.PublicKey}\"])");

        await Load("order.plang", "got");

        if (word) await Closed("got");
        else await Holds("got");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task APermissionSignedWithTheReservedWord_CountsForNothing(bool word)
    {
        At(Anna);
        var context = _app.actor.list.System.Context;
        var me = await Mine();
        var place = new global::app.type.item.path.file.@this(System.IO.Path.Combine(_dir, "outside", "a.txt"),
            _app.type.list["path"].Kinded("file")).Relative(context);
        var row = context.Ok<global::app.type.item.path.@this>(place);
        row.Properties["permission"] = new global::app.module.permission.type.permission.@this(me, new HashSet<Verb> { Verb.read },
            false, _app.type.list[typeof(global::app.module.permission.type.permission.@this)]);
        var signed = await Vouched(me, row, word, global::app.View.Store);
        var provider = (global::app.module.permission.code.Default)_app.Code.Get<global::app.module.permission.code.IPermission>().Item1!;
        await (await _app.store.Set(global::app.module.permission.code.Default.Exact,
            provider.Key(place, Verb.read, context), signed)).IsSuccess();

        var check = new global::app.module.permission.check(context)
        {
            Path = context.Ok<global::app.type.item.path.@this>(place),
            Verb = context.Ok(new global::app.type.item.choice.@this<Verb>(Verb.read,
                _app.type.list[typeof(global::app.type.item.choice.@this<Verb>)])),
        };
        var answer = await new global::app.goal.step.action.composed.@this(check, context).Start(context);

        await Assert.That(answer.Error?.Key).IsEqualTo(word ? "PermissionDenied" : null);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ASavedRunSignedWithTheReservedWord_DoesNotGoOn(bool word)
    {
        await SavedRun();
        var run = await Ctx.Variable.Get("run");
        // a run goes on only under its own word, so the one that must go on is signed with it
        await Ctx.Variable.Set("run", await Vouched(await Mine(), run, word, otherwise: global::app.snapshot.@this.Contract));

        // the signature is asked before the frames: a run of the app's own is past it, whatever it then holds
        var resumed = await Run("snapshot.resume(Snapshot=%run%)");
        await Assert.That(resumed.Error?.Key == "SnapshotNotTheApps").IsEqualTo(word).Because(resumed.Error?.Message ?? "it went on");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ASettingsRowSignedWithTheReservedWord_IsNotRead(bool word)
    {
        const string table = "setting.system", address = "app.module.identity.setting";
        At(Anna);
        var me = await Mine();
        // the actors' settings have a store of their own, opened here as they open it
        var store = _app.Code.Get<global::app.store.code.IStore>().Item1!.Open(
            _app.filesystem.store.Combine("setting").Combine("data.sqlite"), false, Ctx);
        var rows = await store.GetAll<global::app.type.item.@this>(table);
        var all = (await rows.Value())!.Items(Ctx);
        await Assert.That(string.Join(",", all.Select(each => each.Name))).Contains(address);
        var row = all.Single(each => string.Equals(each.Name, address, StringComparison.OrdinalIgnoreCase));
        await row.Value();
        await Assert.That(row.Success).IsTrue().Because($"{row.Error?.Key}: {row.Error?.Message}");
        await (await store.Set(table, address, await Vouched(me, row, word, global::app.View.Store))).IsSuccess();
        await NextRun();

        // a member read as a step reads it, first: it answers why, never nothing
        var member = await new global::app.type.item.variable.parser.@this("%!app.module.identity.setting.identity%", _app.type.list)
            .Whole!.Start(_app.actor.list.System.Context);
        await member.Value();
        var setting = await _app.actor.list.System.Setting.Get(address);
        await setting.Value();

        await Assert.That(setting.Success).IsEqualTo(!word).Because($"{setting.Error?.Key}: {setting.Error?.Message}");
        await Assert.That(member.Success).IsEqualTo(!word).Because($"{member.Error?.Key}: {member.Error?.Message}");
        await Assert.That(member.Error?.Key).IsEqualTo(setting.Error?.Key);
    }
}
