using System.Text.Json.Nodes;
using Identity = global::app.module.identity.Identity;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>What a friend closed and what stays closed: each with a decrypt, so "closed" is said of a value that is
/// there, or with the one error when nothing opens it.</summary>
public partial class EncryptionTests
{
    // %secret% of the app steps run in, under who's signature: what somebody who caught it can send
    private async Task<byte[]> Under(string who)
    {
        var writer = _app;
        At(who);
        var identity = (Identity)(await (await _app.actor.list.System.Identity(_app.actor.list.System.Context)).Value())!;
        _app = writer;
        var signed = await identity.Sign(await Ctx.Variable.Get("secret"), null, null, null, Ctx);
        await signed.IsSuccess();
        await Ctx.Variable.Set("taken", signed);
        return await Wire("taken");
    }

    [Test]
    public async Task CaughtAndSentInByAThird_ItStaysClosed()
    {
        var bob = await PublicKey(Bob);
        await FromBob();
        var sent = await Under(Eve);
        await Assert.That(JsonNode.Parse(sent)!["identity"]!.GetValue<string>()).IsNotEqualTo(bob);
        await Assert.That(LayerIn(sent)["identity"]!.GetValue<string>()).IsEqualTo(bob);

        await Arrives(sent);

        await Closed("got");
        // whoever cares who handed it in asks; decrypt opens what Bob wrote for this app
        await Assert.That(await Read("got!signature.identity")).IsEqualTo(await PublicKey(Eve));
        At(Anna);
        await DecryptOpens("got");
        await Assert.That(await Read("got!type.name")).IsEqualTo("encryption");
    }

    // the trust setting lets through files the app encrypted, and nothing a friend closed
    [Test]
    public async Task ATrustedSigner_OpensNothingAFriendClosed()
    {
        await FromBob();
        var sent = await Under(Eve);
        var eve = await PublicKey(Eve);
        At(Anna);
        await Done($"variable.set(Name=%!crypto.setting.trust%, Value=[\"{eve}\"])");

        await Arrives(sent);

        await Closed("got");
    }

    // the writer is never the app itself: a file it saved carries its own signature, so one sent back would match
    [Test]
    public async Task WhatTheAppClosedForItsOwnKey_AndSentBack_StaysClosed()
    {
        await Friend(Anna, Anna);
        var message = await Encrypted(Anna);
        await Assert.That(LayerIn(message)["part"]!.GetValue<string>()).IsEqualTo("xwing-11");

        await Arrives(message);

        await Closed("got");
        await DecryptOpens("got");
    }

    [Test]
    public async Task OneOfTheAppsOwnWholeKeys_IsUsedByItsPublicHalfAlone()
    {
        At(Anna);
        await Done("key.create(Name=\"work\")");
        await Into("keys", "key.list()");

        var message = await Encrypted(Anna, "keys[0]");

        await Assert.That(LayerIn(message)["part"]!.GetValue<string>()).IsEqualTo("xwing-11");
    }

    [Test]
    public async Task OneInAField_StaysClosed()
    {
        await FromBob();
        await Done("variable.set(Name=%form%, Value={\"card\": %secret%})");
        var message = await Wire("form");

        await Arrives(message);

        await Closed("got.card");
        await DecryptOpens("got.card");
    }

    [Test]
    public async Task ForAKeyTheAppDoesntHave_ItStaysClosed_AndDecryptFails()
    {
        var message = await FromBob();

        await Arrives(message, Carol);

        await Closed("got");
        await Fails("crypto.decrypt(Value=%got%)");
    }

    [Test]
    public async Task OneOverTheSizeCap_FromAFriend_StaysClosed()
    {
        var message = await FromBob();
        At(Anna);
        await Done("variable.set(Name=%!crypto.setting.max%, Value=\"10b\")");

        await Arrives(message);

        await Closed("got");
        await Fails("crypto.decrypt(Value=%got%)");
    }

    // ---- the bytes: the layer read with no signature around it, so only decrypt can refuse ----

    private async Task<JsonObject> FriendLayer(string options = "")
    {
        var layer = LayerIn(await FromBob(options));
        At(Anna);
        // the control for every change: as it is, it opens
        await (await Bare(layer.ToJsonString())).IsSuccess();
        await Closed("got");
        await DecryptOpens("got");
        return layer;
    }

    [Test]
    [Arguments("xchacha20-poly1305")]
    [Arguments("aes-256-gcm")]
    public async Task OneChangeInAnyFieldOfAFriends_IsDecryptFailed(string algorithm)
    {
        if (algorithm == "aes-256-gcm" && !NSec.Cryptography.Aes256Gcm.IsSupported) return;
        var layer = await FriendLayer($", algorithm: \"{algorithm}\"");
        // Changed: every leaf but v, type and part, then the two changes of type
        var changes = Changed(layer).ToList();
        await Assert.That(changes.Count).IsGreaterThanOrEqualTo(7);

        foreach (var (where, changed) in changes)
        {
            var read = await Bare(changed.ToJsonString());
            await Assert.That(read.Success).IsTrue().Because($"a changed {where} is not a malformed layer: {read.Error?.Message}");
            var opened = await Run("crypto.decrypt(Value=%got%)");
            await Assert.That(opened.Error?.Key).IsEqualTo("DecryptFailed").Because($"{where} changed: {opened.Error?.Message ?? "it opened"}");
        }
    }

    [Test]
    public async Task EveryMalformedFriendsLayer_IsTheOneError()
    {
        var layer = await FriendLayer();
        await Assert.That((await Bare(Changed(layer).First().changed.ToJsonString(), "other")).Success).IsTrue();

        string With(System.Action<JsonObject> change)
        {
            var changed = (JsonObject)layer.DeepClone();
            change(changed);
            return changed.ToJsonString();
        }
        string Short(JsonObject l, string field) => l[field]!.GetValue<string>()[..^4];
        var wrong = new List<(string how, string bytes)>();
        foreach (var field in new[] { "v", "type", "part", "identity", "ciphertext", "check", "nonce", "value" })
        {
            wrong.Add(($"no {field}", With(l => l.Remove(field))));
            var row = $"\"{field}\":{layer[field]!.ToJsonString()}";
            wrong.Add(($"{field} twice", layer.ToJsonString().Replace(row, row + "," + row)));
        }
        foreach (var field in new[] { "surprise", "key", "salt", "name" }) wrong.Add(($"a {field}", With(l => l[field] = "AAAA")));
        foreach (var field in new[] { "ciphertext", "check", "nonce" }) wrong.Add(($"a short {field}", With(l => l[field] = Short(l, field))));
        wrong.Add(("an identity too long", With(l => l["identity"] = new string('A', 4097))));
        wrong.Add(("v 2", With(l => l["v"] = 2)));
        wrong.Add(("a later draft's part", With(l => l["part"] = "xwing-12")));
        wrong.Add(("the own part's name", With(l => l["part"] = "secret")));

        // the one error there is: the own part's layer with a field too many
        var mine = await LayerOfSecret("mine.plang");
        mine["surprise"] = "x";
        var one = (await Bare(mine.ToJsonString(), "bad")).Error!;

        foreach (var (how, bytes) in wrong)
        {
            await Assert.That(bytes).IsNotEqualTo(layer.ToJsonString()).Because(how);
            var read = await Bare(bytes, "bad");
            await Assert.That(read.Success).IsFalse().Because($"a layer with {how} was read");
            await Assert.That(read.Error!.Key).IsEqualTo(one.Key).Because(how);
            await Assert.That(read.Error.Message).IsEqualTo(one.Message).Because(how);
        }
    }
}
