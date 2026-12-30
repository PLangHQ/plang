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
        // another version or part is a form nobody knows: malformed, not a changed value (below)
        foreach (var path in Leaves(layer, []).Where(path => path is not (["@schema"] or ["v"] or ["type"] or ["part"])))
        {
            var changed = (JsonObject)layer.DeepClone();
            var owner = changed;
            foreach (var step in path[..^1]) owner = owner[step]!.AsObject();
            var value = owner[path[^1]]!.AsValue();
            owner[path[^1]] = value.TryGetValue<string>(out var text) ? Flipped(text)
                : value.TryGetValue<long>(out var number) ? number + 1
                : (JsonNode)!value.GetValue<bool>();
            yield return (string.Join('.', path), changed);
        }

        // an algorithm that isn't loaded is not malformed
        var unloaded = (JsonObject)layer.DeepClone();
        unloaded["type"] = "rot13";
        yield return ("type, to one there is none", unloaded);

        // the other algorithm, with a nonce of its length, so only what is bound tells
        var other = (JsonObject)layer.DeepClone();
        var (type, nonce) = (layer["type"]!.GetValue<string>(), layer["nonce"]!.GetValue<string>());
        other["type"] = type == "aes-256-gcm" ? "xchacha20-poly1305" : "aes-256-gcm";
        other["nonce"] = type == "aes-256-gcm" ? nonce + nonce : nonce[..(nonce.Length / 2)];
        yield return ("type, to the other algorithm", other);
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
    [Arguments("aes-256-gcm")]
    public async Task OneChangeInAnyField_IsDecryptFailed(string algorithm)
    {
        if (algorithm == "aes-256-gcm" && !NSec.Cryptography.Aes256Gcm.IsSupported) return;
        await Done(Order);
        await Encrypt("order", options: $"algorithm: \"{algorithm}\"");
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

    // every way a layer is malformed, each from the one that reads
    private static IEnumerable<(string how, string layer)> Malformed(JsonObject layer)
    {
        string With(System.Action<JsonObject> change)
        {
            var changed = (JsonObject)layer.DeepClone();
            change(changed);
            return changed.ToJsonString();
        }

        foreach (var field in new[] { "v", "type", "part", "key", "salt", "nonce", "value" })
        {
            yield return ($"no {field}", With(l => l.Remove(field)));
            var whole = layer.ToJsonString();
            var row = $"\"{field}\":{layer[field]!.ToJsonString()}";
            yield return ($"{field} twice", whole.Replace(row, row + "," + row));
        }
        yield return ("a field of its own", With(l => l["surprise"] = "x"));
        yield return ("a name", With(l => l["name"] = "order"));
        yield return ("v 2", With(l => l["v"] = 2));
        yield return ("another part", With(l => l["part"] = "other"));
        yield return ("a short salt", With(l => l["salt"] = l["salt"]!.GetValue<string>()[..^4]));
        yield return ("a short nonce", With(l => l["nonce"] = l["nonce"]!.GetValue<string>()[..^4]));
        yield return ("a value that is no base64url", With(l => l["value"] = "!!!!"));
    }

    // rules 1 and 27: one error for every reason, which says nothing of what the reader looked at
    [Test]
    public async Task EveryMalformedLayer_IsTheSameError()
    {
        var layer = await LayerOfSecret();
        await (await Bare(layer.ToJsonString())).IsSuccess();
        var errors = new List<(string how, string? key, string? message)>();

        foreach (var (how, bytes) in Malformed(layer))
        {
            await Assert.That(bytes).IsNotEqualTo(layer.ToJsonString()).Because(how);
            var read = await Bare(bytes, "bad");
            await Assert.That(read.Success).IsFalse().Because($"a layer with {how} was read");
            errors.Add((how, read.Error!.Key, read.Error.Message));
        }

        foreach (var (how, key, message) in errors)
        {
            await Assert.That(key).IsEqualTo(errors[0].key).Because(how);
            await Assert.That(message).IsEqualTo(errors[0].message).Because(how);
        }
        await Assert.That(errors[0].message).DoesNotContain("surprise");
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

        var read = await Run("file.read(Path=\"bare.plang\")");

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
        // arrived and still closed: it says it is encrypted while it holds the signature it came with
        await Assert.That(await Read("got!encryption")).IsNotNull();
        await Decrypt("got");
        await Holds("back");
    }

    // what tells a url from a file is the path's own word for how long a signature on it is good
    [Test]
    public async Task TheAppsOwnBytes_FromAUrlStayClosed_AndFromAFileOpen()
    {
        await Secret();
        await Save("secret", "order.plang");
        var bytes = System.IO.File.ReadAllBytes(File("order.plang"));

        async Task Read(string from, string name)
        {
            await NextRun();
            var read = await _app.type.list.Plang.Decode(bytes, Ctx, global::app.View.Out,
                origin: global::app.type.item.path.@this.Resolve(from, Ctx));
            await (read).IsSuccess();
            await Ctx.Variable.Set(name, read);
        }

        await Read("https://example.com/order.plang", "sent");
        await Closed("sent");

        await Read("order.plang", "kept");
        await Holds("kept");
    }

    // only the Data's own answer is !encryption: a property of that name that was sent is none
    [Test]
    public async Task ASentPropertyNamedEncryption_DoesNotAnswer()
    {
        await Done(Order);
        await Done("variable.set(Name=%order!note%, Value=\"xchacha20-poly1305\")");
        await Save("order", "order.plang");
        var record = Unsigned(JsonNode.Parse(System.IO.File.ReadAllText(File("order.plang")))!).ToJsonString();
        var note = "\"note\":";
        await Assert.That(record).Contains(note);
        await (await Bare(record, "noted")).IsSuccess();
        await Assert.That(await Read("noted!note")).IsEqualTo("xchacha20-poly1305");

        await (await Bare(record.Replace(note, "\"encryption\":"))).IsSuccess();

        await Holds("got");
        await Assert.That(await Read("got!encryption")).IsNull();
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
        // opened first: a property of a file nobody has opened isn't found, encrypted or not
        if (at == "holder!card") await Done("assert.compare(Left=%holder%, Operator=\"==\", Right=\"x\")");

        await Closed(at);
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

        await Closed("form.card");
    }

    // ---- the cap (rule 10) ----

    // too big is no error: it stays closed (its characters are looked at, and none decoded)
    [Test]
    public async Task AValueOverTheCap_IsRefusedByItsLengthAlone()
    {
        var layer = await LayerOfSecret();
        layer["value"] = new string('A', 10_000);
        await Done("variable.set(Name=%!crypto.setting.max%, Value=\"1kb\")");

        var read = await Bare(layer.ToJsonString());

        await Assert.That(read.Success).IsTrue().Because($"{read.Error?.Key}: {read.Error?.Message}");
        await Fails("crypto.decrypt(Value=%got%)");
    }

    // ---- the signature inside (rules 21 and 28) ----

    // the value was signed by an identity this app no longer holds, so it holds, and is by somebody else. Inside what
    // the app's own key closed only the app's own may stand: trusting that key lets nothing through
    [Test]
    public async Task AnInnerSignatureByAnother_IsDecryptFailed_TrustedOrNot()
    {
        await Done("key.create(Name=\"home\")");
        var gone = ((Identity)(await (await Done("identity.create(Name=\"gone\", Default=true)")).Value())!).PublicKey;
        await Done(Order);
        await Encrypt("order", options: "key: \"home\"");
        await Save("secret", "order.plang");
        var layer = Layer("order.plang");
        // it opens while that identity is the app's, so nothing else is wrong with it
        await (await Bare(layer.ToJsonString())).IsSuccess();
        await Decrypt("got");
        await Holds("back");
        var system = _app.actor.list.System.Context;
        var identities = await system.Setting.Get<global::app.module.identity.setting.@this>();
        identities.Identity = new global::app.type.item.list.@this<Identity>(
            identities.Identity.Items().Where(each => each.PublicKey != gone).ToList(), identities.Identity.Type);
        await (await system.Setting.Save(identities)).IsSuccess();
        await (await Bare(layer.ToJsonString())).IsSuccess();

        await Fails("crypto.decrypt(Value=%got%)");

        await Done($"variable.set(Name=%!crypto.setting.trust%, Value=[\"{gone}\"])");
        await Fails("crypto.decrypt(Value=%got%)");
    }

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
