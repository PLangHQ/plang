using System.Text.Json.Nodes;
using Identity = global::app.module.identity.Identity;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>What opens a layer and what leaves it closed: the bytes bound into it (rules 1, 7), its strict read (1, 27),
/// whose signature stands over it (21, 26 to 28, 33) and the size cap (10).</summary>
public partial class EncryptionTests
{
    // ---- the bytes: read with no signature around them, so only the layer can refuse ----

    // the control for every one below: the layer as it is, read the same way, opens
    [Test]
    public async Task TheLayerAlone_Unchanged_StaysClosed_AndDecryptOpensIt()
    {
        var layer = await LayerOfSecret();

        await (await Bare(layer.ToJsonString())).IsSuccess();

        // rule 28: with nobody's signature over it, it does not open by itself
        await Closed("got");
        await Decrypt("got");
        await Holds("back");
    }

    // every text, number and flag the layer holds outside the closed bytes, and the closed bytes, each changed alone
    private static IEnumerable<(string where, JsonObject changed)> Changed(JsonObject layer)
    {
        IEnumerable<string[]> Leaves(JsonNode? node, string[] at) => node switch
        {
            JsonObject o => o.SelectMany(each => Leaves(each.Value, [.. at, each.Key])),
            JsonValue => [at],
            _ => [],
        };
        foreach (var path in Leaves(layer, []).Where(path => path[0] != "@schema"))
        {
            var changed = (JsonObject)layer.DeepClone();
            var owner = changed;
            foreach (var step in path[..^1]) owner = owner[step]!.AsObject();
            var value = owner[path[^1]]!.AsValue();
            owner[path[^1]] = path is ["type"] ? "aes-256-gcm"
                : value.TryGetValue<string>(out var text) ? Flipped(text)
                : value.TryGetValue<long>(out var number) ? number + 1
                : (JsonNode)!value.GetValue<bool>();
            yield return (string.Join('.', path), changed);
        }
    }

    // one character other than it was, still of base64url's alphabet
    private static string Flipped(string text)
    {
        var at = text.Length / 2;
        return text.Length == 0 ? "A" : text[..at] + (text[at] == 'A' ? 'B' : 'A') + text[(at + 1)..];
    }

    // rules 1 and 7
    [Test]
    [Arguments("xchacha20-poly1305")]
    public async Task OneChangeInAnyField_IsDecryptFailed(string algorithm)
    {
        await Done(Order);
        await Encrypt("order", options: $", Algorithm=\"{algorithm}\"");
        await Save("secret", "order.plang");
        var layer = Layer("order.plang");
        await (await Bare(layer.ToJsonString())).IsSuccess();
        await Decrypt("got");
        var changes = Changed(layer).ToList();
        await Assert.That(changes.Count).IsGreaterThanOrEqualTo(3);

        foreach (var (where, changed) in changes)
        {
            var read = await Bare(changed.ToJsonString());
            await Assert.That(read.Success).IsTrue().Because($"a changed {where} is not a malformed layer: {read.Error?.Message}");
            var opened = await Run("crypto.decrypt(Value=%got%)");
            await Assert.That(opened.Error?.Key).IsEqualTo("DecryptFailed").Because($"{where} changed: {opened.Error?.Message ?? "it opened"}");
        }
    }

    // rules 1 and 27
    [Test]
    [Arguments("surprise", "\"x\"")]
    [Arguments("name", "\"order\"")]
    [Arguments("properties", "{}")]
    [Arguments("signature", "{}")]
    public async Task AFieldTheLayerDoesNotHave_IsAnErrorAtTheRead(string field, string value)
    {
        var layer = await LayerOfSecret();
        await (await Bare(layer.ToJsonString())).IsSuccess();
        layer[field] = JsonNode.Parse(value);

        var read = await Bare(layer.ToJsonString(), "bad");

        await Assert.That(read.Success).IsFalse().Because($"a layer with '{field}' was read");
    }

    // rules 1 and 27
    [Test]
    public async Task AFieldGivenTwice_IsAnErrorAtTheRead()
    {
        var layer = (await LayerOfSecret()).ToJsonString();
        await (await Bare(layer)).IsSuccess();
        var type = "\"type\":\"xchacha20-poly1305\"";
        await Assert.That(layer).Contains(type);

        var read = await Bare(layer.Replace(type, type + "," + type), "bad");

        await Assert.That(read.Success).IsFalse().Because("a layer with its type twice was read");
    }

    // ---- what does not open stays a value, and is no error (rule 27) ----

    [Test]
    public async Task AnotherAppsFile_ReadsAndStaysClosed_AndItsDecryptFails()
    {
        await Secret();
        await Save("secret", "order.plang");
        var saved = System.IO.File.ReadAllBytes(File("order.plang"));
        _app = App("second");
        System.IO.File.WriteAllBytes(File("order.plang", "second"), saved);

        await Load("order.plang", "got");

        await Closed("got");
        await Fails("crypto.decrypt(Value=%got%)");
    }

    // a sub app's key is its own: its maker's file does not open there
    [Test]
    public async Task ASubAppsEncrypt_MakesAKeyOfItsOwn_AndItsMakersFileDoesNotOpenThere()
    {
        await Secret();
        await Save("secret", "order.plang");
        var sub = System.IO.Directory.CreateDirectory(File("sub")).FullName;
        System.IO.File.Copy(File("order.plang"), System.IO.Path.Combine(sub, "order.plang"));
        var maker = _app;
        _app = maker.actor.list.User.Sub(sub);
        _apps.Insert(0, _app);

        await Load("order.plang", "got");
        await Closed("got");
        await Secret();

        await Into("keys", "key.list()");
        await Assert.That(await Read("keys.count")).IsEqualTo("1");
        await Fails("crypto.decrypt(Value=%got%)");
        _app = maker;
    }

    // ---- whose signature stands over it (rules 21 and 28) ----

    // %secret% under another identity's signature, saved as order.plang: the file a stranger made of it
    private async Task<string> SignedByAnother()
    {
        var other = App("other");
        var theirs = other.actor.list.System.Context;
        var identity = (Identity)(await (await other.actor.list.System.Identity(theirs)).Value())!;
        var secret = await Secret();
        var signed = await identity.Sign(secret, null, null, null, Ctx);
        await signed.IsSuccess();
        await Ctx.Variable.Set("foreign", signed);
        await Save("foreign", "order.plang");
        await NextRun();
        return identity.PublicKey;
    }

    [Test]
    public async Task UnderAnothersSignature_ItStaysClosed_AndDecryptOpensIt()
    {
        var stranger = await SignedByAnother();

        await Load("order.plang", "got");

        await Assert.That(await Read("got!signature.identity")).IsEqualTo(stranger);
        await Closed("got");
        await Decrypt("got");
        await Holds("back");
    }

    [Test]
    public async Task AKeyInTheTrustSetting_IsLetThrough()
    {
        var friend = await SignedByAnother();
        await Done($"variable.set(Name=%!crypto.setting.trust%, Value=[\"{friend}\"])");

        await Load("order.plang", "got");

        await Holds("got");
    }

    // an archived identity is still the app's
    [Test]
    public async Task AFileSignedByAnIdentitySinceArchived_StillOpens()
    {
        await Secret();
        await Save("secret", "order.plang");
        await Done("identity.create(Name=\"second\", Default=true)");
        await Done("identity.archive(Name=\"default\")");
        await NextRun();

        await Load("order.plang", "got");

        await Holds("got");
    }

    // a file with no signature is not read at all, encrypted or not (rule 28)
    [Test]
    public async Task ALayerInAFileWithNoSignature_IsNotRead()
    {
        var layer = await LayerOfSecret();
        System.IO.File.WriteAllText(File("bare.plang"), layer.ToJsonString());
        await NextRun();
        await Load("bare.plang", "got");

        var read = await Run("variable.set(Name=%x%, Value=%got.total%)");

        await Assert.That(read.Error?.Key).IsEqualTo("UnsignedPlang").Because(read.Error?.Message ?? "it was read");
    }

    // ---- never from the wire (rule 21) ----

    [Test]
    public async Task TheAppsOwnFileSentBackOverTheWire_StaysClosed()
    {
        await Secret();
        await Save("secret", "order.plang");
        var bytes = System.IO.File.ReadAllBytes(File("order.plang"));
        await NextRun();

        var arrived = await _app.type.list.Plang.Decode(bytes, Ctx, global::app.View.Out);

        await (arrived).IsSuccess();
        await Ctx.Variable.Set("got", arrived);
        await Closed("got");
        await Assert.That(await Read("got!encryption")).IsNull();
        await Decrypt("got");
        await Holds("back");
    }

    // ---- only the whole of what is read opens (rules 26 and 33) ----

    [Test]
    [Arguments("variable.set(Name=%holder%, Value={\"card\": %secret%})", "holder.card")]
    [Arguments("variable.set(Name=%holder%, Value=[%secret%])", "holder[0]")]
    [Arguments("variable.set(Name=%holder%, Value=\"x\"); variable.set(Name=%holder!card%, Value=%secret%)", "holder!card")]
    public async Task OneInsideAnotherValue_IsSavedAndReadBackClosed(string holds, string at)
    {
        await Secret();
        foreach (var step in holds.Split("; ")) await Done(step);
        await Save("holder", "holder.plang");
        await NextRun();

        await Load("holder.plang", "holder");

        await Closed("holder");
        await Into("back", $"crypto.decrypt(Value=%{at}%)");
        await Holds("back");
    }

    // a field of json a sender wrote is json, whatever it looks like
    [Test]
    public async Task ALayerInAFieldOfJson_DoesNotOpen()
    {
        var layer = await LayerOfSecret();
        System.IO.File.WriteAllText(File("form.json"), new JsonObject { ["card"] = layer }.ToJsonString());
        await NextRun();

        await Load("form.json", "form");

        await Closed("form");
    }

    // rule 33: what arrived and stayed closed goes on as it came, or as a value; never the file's own layer
    [Test]
    [Arguments("variable.set(Name=%kept%, Value=%got%)")]
    [Arguments("variable.set(Name=%kept%, Value=%got%); variable.set(Name=%kept!note%, Value=\"seen\")")]
    [Arguments("variable.set(Name=%kept%, Value=[]); list.add(ListName=%kept%, Value=%got%)")]
    [Arguments("variable.set(Name=%kept%, Value={\"form\": %got%})")]
    public async Task AnArrivedClosedValue_SavedByTheApp_NeverOpensByItself(string keeps)
    {
        await Secret();
        await Save("secret", "sent.plang");
        var bytes = System.IO.File.ReadAllBytes(File("sent.plang"));
        await NextRun();
        var arrived = await _app.type.list.Plang.Decode(bytes, Ctx, global::app.View.Out);
        await (arrived).IsSuccess();
        await Ctx.Variable.Set("got", arrived);
        foreach (var step in keeps.Split("; ")) await Done(step);

        await Save("kept", "kept.plang");
        // under the signature it came with it is as it was sent; the app's own file would open it, and that one is
        // the test of the file read from disk. Every other keeping is signed by the app, and stays closed
        if (keeps == "variable.set(Name=%kept%, Value=%got%)") return;
        await NextRun();
        await Load("kept.plang", "read");

        await Closed("read");
    }

    // rule 33: a closed value from a file goes on under the signature it came with
    [Test]
    public async Task AClosedValue_SavedAsItCame_CarriesTheSignatureItCameWith()
    {
        var stranger = await SignedByAnother();
        await Load("order.plang", "got");

        await Save("got", "passed.plang");

        var root = JsonNode.Parse(System.IO.File.ReadAllText(File("passed.plang")))!;
        await Assert.That(root["identity"]!.GetValue<string>()).IsEqualTo(stranger);
        await Assert.That(root["value"]!["@schema"]!.GetValue<string>()).IsEqualTo("encryption");
    }

    // ---- the cap (rule 10) ----

    [Test]
    public async Task OneOverTheSizeCap_StaysClosed_AndItsDecryptFails()
    {
        await Secret();
        await Save("secret", "order.plang");
        await NextRun();
        await Done("variable.set(Name=%!crypto.setting.max%, Value=\"10b\")");

        await Load("order.plang", "got");

        await Closed("got");
        await Fails("crypto.decrypt(Value=%got%)");
    }
}
