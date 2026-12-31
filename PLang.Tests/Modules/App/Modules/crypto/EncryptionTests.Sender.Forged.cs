using System.Text;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>What a Data says signed it was checked by the read that brought it. A layer deeper in, naming somebody who never
/// signed it, is taken nowhere, whatever view the bytes are read in.</summary>
public partial class EncryptionTests
{
    // Bob's order as he signed it, its total changed since
    private async Task<string> ChangedSinceBob()
    {
        var bobs = Encoding.UTF8.GetString(await BobsOrder());
        // the total alone: his time, nonce and hash may hold those digits too
        await Assert.That(bobs.Split("\"value\":42").Length).IsEqualTo(2).Because(bobs);
        return bobs.Replace("\"value\":42", "\"value\":99");
    }

    // where the layer lies, and the path to it once read as %got%
    private static (string body, string path) Laid(string where, string layer, bool isLayer = true)
    {
        var record = isLayer ? $"{RecordStart},\"value\":{layer}}}" : layer;
        return where switch
        {
            "a record" => ($"{{\"app\":{{\"token\":{record}}}}}", "got.app.token"),
            "alone" => ($"{{\"app\":{{\"token\":{layer}}}}}", "got.app.token"),
            "a list" => ($"{{\"app\":{{\"token\":[{record}]}}}}", "got.app.token[0]"),
            "a list's own record" => ($"{{\"app\":{{\"token\":{Of("list", $"[{record}]")}}}}}", "got.app.token[0]"),
            "a property" => ($"{{\"app\":{{\"token\":{Of("text", "\"x\"")[..^1]},\"properties\":{{\"p\":{record}}}}}}}}}", "got.app.token!p"),
            "a program's property" => ($"{{\"app\":{{\"token\":{Of("text", "\"x\"")[..^1]},\"property\":{{\"p\":{record}}}}}}}}}", "got.app.token.p"),
            _ => throw new System.ArgumentException(where),
        };
    }

    private async Task NobodySaysBob(string path, string bob)
    {
        var by = await Run($"variable.set(Name=%by%, Value=\"by %{path}!signature.identity%\")");
        if (by.Success) await Assert.That(await Read("by")).DoesNotContain(bob);
        var verified = await Run($"signing.verify(Data=%{path}%)");
        await Assert.That(verified.Success).IsFalse().Because("it was verified");
        // held by a variable of its own
        if (!(await Run($"variable.set(Name=%t%, Value=%{path}%)")).Success) return;
        await Assert.That((await Ctx.Variable.Get("t")).Signature?.All.Any(one => one.Identity.PublicKey == bob) ?? false).IsFalse();
        await Assert.That((await Run("signing.verify(Data=%t%)")).Success).IsFalse().Because("it was verified");
    }

    // a stranger's run and a stranger's dict, then the same bytes where the app keeps its own rows: signed by her, and by
    // nobody
    [Test]
    [MatrixDataSource]
    public async Task ASignatureForgedDeeperIn_IsNobodys(
        [Matrix("snapshot", "dict")] string type,
        [Matrix("a record", "alone", "a list", "a list's own record", "a property", "a program's property")] string where,
        [Matrix("a message", "a store row", "a store row nobody signed")] string from)
    {
        var bob = await PublicKey(Bob);
        var (body, path) = Laid(where, await ChangedSinceBob());
        var record = Of(type, body);
        var bytes = from == "a store row nobody signed" ? Encoding.UTF8.GetBytes(record) : await Signed(record, Eve);
        At(Anna);

        var read = await _app.type.list.Plang.Decode(bytes, Ctx, from == "a message" ? global::app.View.Out : global::app.View.Store);
        if (!read.Success) return;
        await Ctx.Variable.Set("got", read);

        var used = await Run($"variable.set(Name=%used%, Value=\"says %{path}.total%\")");
        await Assert.That(used.Success).IsFalse().Because(used.Success ? await Read("used") : "");
        await NobodySaysBob(path, bob);
    }

    // passed on unopened into a file closed with the app's own key, which is opened in the store's view: the app signed that
    // it closed it, and nothing of who signed what is in it
    [Test]
    [MatrixDataSource]
    public async Task ASignatureForgedDeeperIn_ClosedByTheApp_IsNobodys([Matrix("snapshot", "dict")] string type,
        [Matrix("a record", "a list", "a list's own record", "a property")] string where)
    {
        var bob = await PublicKey(Bob);
        var (body, path) = Laid(where, await ChangedSinceBob());
        At(Anna);
        await Ctx.Variable.Set("theirs", Unopened(type, body));
        var saved = await Run("file.save(Path=\"kept.plang\", Value=%theirs%, Encryption={})");
        if (!saved.Success) return;
        await NextRun();
        var read = await Run("file.read(Path=\"kept.plang\")");
        if (!read.Success) return;
        await Ctx.Variable.Set("got", read);

        await Assert.That((await Run($"variable.set(Name=%used%, Value=\"says %{path}.total%\")")).Success).IsFalse();
        await NobodySaysBob(path, bob);
    }

    // the same places with a value nobody claims to have signed are read
    [Test]
    [MatrixDataSource]
    public async Task AValueDeeperIn_IsRead(
        [Matrix("snapshot", "dict")] string type,
        [Matrix("a record", "alone", "a list", "a list's own record", "a property", "a program's property")] string where,
        [Matrix("a message", "a store row", "a store row nobody signed")] string from)
    {
        // a message says nothing about a value, but in a run
        if (type == "dict" && where == "a property" && from == "a message") return;
        var (body, path) = Laid(where, Of("dict", "{\"total\":99}"), isLayer: false);
        var record = Of(type, body);
        var bytes = from == "a store row nobody signed" ? Encoding.UTF8.GetBytes(record) : await Signed(record, Eve);
        At(Anna);

        var read = await _app.type.list.Plang.Decode(bytes, Ctx, from == "a message" ? global::app.View.Out : global::app.View.Store);
        await read.IsSuccess();
        await Ctx.Variable.Set("got", read);

        await Done($"variable.set(Name=%used%, Value=\"says %{path}.total%\")");
        await Assert.That(await Read("used")).IsEqualTo("says 99");
    }

    // in a field beside the value of the record right under the signature: only its value may be a layer, signed or changed
    [Test]
    [Arguments("property", "got.p", false, true)]
    [Arguments("property", "got.p", true, true)]
    [Arguments("properties", "got!p", true, true)]
    [Arguments("property", "got.p", false, false)]
    [Arguments("property", "got.p", true, false)]
    [Arguments("properties", "got!p", true, false)]
    public async Task ALayerInAFieldOfTheTopRecord_IsRefused(string field, string path, bool stored, bool isChanged)
    {
        var layer = isChanged ? await ChangedSinceBob() : Encoding.UTF8.GetString(await BobsOrder());
        var bytes = await Signed($"{Of("text", "\"x\"")[..^1]},\"{field}\":{{\"p\":{RecordStart},\"value\":{layer}}}}}}}", Eve);
        At(Anna);

        var read = await _app.type.list.Plang.Decode(bytes, Ctx, stored ? global::app.View.Store : global::app.View.Out);
        if (!read.Success) return;
        await Ctx.Variable.Set("got", read);

        await Assert.That((await Run($"variable.set(Name=%used%, Value=\"says %{path}.total%\")")).Success).IsFalse();
    }

    // the layer as the body itself, and in a record that is the body
    [Test]
    [MatrixDataSource]
    public async Task ASignatureForgedAsTheBody_IsNobodys([Matrix("snapshot", "dict")] string type, [Matrix(true, false)] bool isInRecord,
        [Matrix(true, false)] bool stored)
    {
        var bob = await PublicKey(Bob);
        var layer = await ChangedSinceBob();
        var bytes = await Signed(Of(type, isInRecord ? $"{RecordStart},\"value\":{layer}}}" : layer), Eve);
        At(Anna);

        var read = await _app.type.list.Plang.Decode(bytes, Ctx, stored ? global::app.View.Store : global::app.View.Out);
        if (!read.Success) return;
        await Ctx.Variable.Set("got", read);

        // the message is Eve's, whatever is in it
        var by = await Run("variable.set(Name=%by%, Value=\"by %got!signature.identity%\")");
        if (by.Success) await Assert.That(await Read("by")).DoesNotContain(bob);
        await Assert.That((await Run("variable.set(Name=%used%, Value=\"says %got.total%\")")).Success).IsFalse();
    }

    // a signature that is a value may be over a record with a layer: it says nothing for the value it is over, so what is
    // in it is nobody's either
    [Test]
    [Arguments("snapshot")]
    [Arguments("dict")]
    public async Task ASignatureThatIsAValue_OverAForgedLayer_SaysNothingOfIt(string type)
    {
        var bob = await PublicKey(Bob);
        var eves = Encoding.UTF8.GetString(await Signed($"{RecordStart},\"value\":{await ChangedSinceBob()}}}", Eve));
        var bytes = await Signed(Of(type, $"{{\"app\":{{\"token\":{Of("signature", eves)}}}}}"), Eve);

        await Arrives(bytes);

        await Done("variable.set(Name=%s%, Value=%got.app.token%)");
        await Assert.That(await (await Ctx.Variable.Get("s")).Value()).IsTypeOf<global::app.type.item.signature.@this>();
        var by = await Run("variable.set(Name=%by%, Value=\"by %got.app.token.data!signature.identity%\")");
        if (by.Success) await Assert.That(await Read("by")).DoesNotContain(bob);
        await Assert.That((await Run("signing.verify(Data=%got.app.token.data%)")).Success).IsFalse();
    }
}
