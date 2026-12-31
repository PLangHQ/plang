using NSec.Cryptography;
using System.Buffers.Binary;
using System.Buffers.Text;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Identity = global::app.module.identity.Identity;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// A friend's layer made by hand, from the plan's table of bytes (decision 34) and not from the runtime: what a friend
/// with their own code can send. The one made right opens, which is also the proof that the format is what the plan says;
/// each of the others has one thing wrong that no program's <c>encrypt</c> could make.
/// </summary>
public partial class EncryptionTests
{
    [DllImport("libsodium")] private static extern int sodium_init();
    [DllImport("libsodium")] private static extern int crypto_kem_xwing_enc(byte[] ciphertext, byte[] shared, byte[] publicKey);

    // a form and its fields, each after its length as 4 bytes, big-endian
    private static byte[] Bytes(string form, params byte[][] fields)
    {
        using var bytes = new System.IO.MemoryStream();
        foreach (var field in (byte[][])[Encoding.UTF8.GetBytes(form), .. fields])
        {
            var length = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(length, field.Length);
            bytes.Write(length);
            bytes.Write(field);
        }
        return bytes.ToArray();
    }

    // closed bytes for a public half, in a layer that says writer wrote them
    private static JsonObject Forge(byte[] closed, string publicKey, string writer, string type = "xchacha20-poly1305")
    {
        const string part = "xwing-11";
        var half = Base64Url.DecodeFromChars(publicKey);
        byte[] ciphertext = new byte[1120], shared = new byte[32];
        if (sodium_init() < 0 || crypto_kem_xwing_enc(ciphertext, shared, half) != 0)
            throw new System.InvalidOperationException("libsodium made no ciphertext");

        byte[] Derived(string form, int count) => KeyDerivationAlgorithm.HkdfSha256.DeriveBytes(shared, [],
            Bytes(form, Encoding.UTF8.GetBytes(type), Encoding.UTF8.GetBytes(part), SHA256.HashData(half)), count);

        AeadAlgorithm algorithm = type == "aes-256-gcm" ? AeadAlgorithm.Aes256Gcm : AeadAlgorithm.XChaCha20Poly1305;
        var check = Derived("plang encryption check 1", 16);
        var nonce = RandomNumberGenerator.GetBytes(algorithm.NonceSize);
        var bound = Bytes("plang encryption 1", Encoding.UTF8.GetBytes(type), Encoding.UTF8.GetBytes(part),
            Encoding.UTF8.GetBytes(writer), ciphertext, check, nonce);
        using var key = Key.Import(algorithm, Derived("plang encryption key 1", 32), KeyBlobFormat.RawSymmetricKey);

        return new JsonObject
        {
            ["@schema"] = "encryption", ["v"] = 1, ["type"] = type, ["part"] = part, ["identity"] = writer,
            ["ciphertext"] = Base64Url.EncodeToString(ciphertext), ["check"] = Base64Url.EncodeToString(check),
            ["nonce"] = Base64Url.EncodeToString(nonce),
            ["value"] = Base64Url.EncodeToString(algorithm.Encrypt(key, nonce, bound, closed)),
        };
    }

    // the word that says who a friend's value is for
    private static string For(string publicKey)
        => "plang encryption for " + Base64Url.EncodeToString(SHA256.HashData(Base64Url.DecodeFromChars(publicKey)));

    // the public half who hands out
    private async Task<string> Half(string who)
    {
        At(who);
        await Into("mine", "key.get()");
        return (await Read("mine.publicKey"))!;
    }

    private async Task<Identity> Signer(string who)
    {
        At(who);
        return (Identity)(await (await _app.actor.list.System.Identity(_app.actor.list.System.Context)).Value())!;
    }

    // %message% as it lies inside a friend's layer: signed by who, with the contracts said, in the form that is sent
    private async Task<byte[]> Inner(string who, params string[] contracts)
        => await (await InnerSigned(who, contracts)).AsSigned();

    private async Task<global::app.data.@this> InnerSigned(string who, params string[] contracts)
    {
        var identity = await Signer(who);
        await Done(Message);
        global::app.data.@this<global::app.type.item.list.@this>? asserted = null;
        if (contracts.Length > 0)
        {
            await Done($"variable.set(Name=%contracts%, Value=[{string.Join(", ", contracts.Select(c => $"\"{c}\""))}])");
            asserted = new("", (global::app.type.item.list.@this)(await (await Ctx.Variable.Get("contracts")).Value())!, context: Ctx);
        }
        var signed = await identity.Sign((await Ctx.Variable.Get("message")).Copy(), global::app.View.Out, null, asserted, Ctx);
        await signed.IsSuccess();
        return signed;
    }

    // the layer as its sender puts it on the wire: the whole of the message, under the sender's signature
    private async Task<byte[]> Sent(JsonObject layer, string sender)
    {
        var identity = await Signer(sender);
        byte[] Field(string name) => Base64Url.DecodeFromChars(layer[name]!.GetValue<string>());
        var types = _app.type.list;
        // made here and not read, as the sender's own code makes it: one that was read is written as a value (rule 33)
        var made = new global::app.module.crypto.type.encryption.XWing(
            types[typeof(global::app.module.crypto.type.encryption.@this)].Kinded(layer["type"]!.GetValue<string>()),
            new Identity(types[typeof(Identity)]) { PublicKey = layer["identity"]!.GetValue<string>() },
            Field("ciphertext"), Field("check"), Field("nonce"), _ => Field("value"));
        var signed = await identity.Sign(new global::app.data.@this("forged", made, context: Ctx) { Encryption = made },
            null, null, null, Ctx);
        await signed.IsSuccess();
        var message = await signed.AsSigned();
        // what goes on the wire is the layer made by hand, field for field
        await Assert.That(JsonNode.DeepEquals(LayerIn(message), layer)).IsTrue()
            .Because($"made {layer.ToJsonString()}, sent {LayerIn(message).ToJsonString()}");
        return message;
    }

    // at who: decrypt refuses it, and so it stays closed when it arrives from sender
    private async Task Refused(JsonObject layer, string who = Anna, string sender = Bob)
    {
        At(who);
        await (await Bare(layer.ToJsonString())).IsSuccess();
        await Fails("crypto.decrypt(Value=%got%)");

        var message = await Sent(layer, sender);
        await Assert.That(LayerIn(message)["@schema"]!.GetValue<string>()).IsEqualTo("encryption");
        await Arrives(message, who, "arrived");
        await Closed("arrived");
        await Fails("crypto.decrypt(Value=%arrived%)");
    }

    // the control for every one below
    [Test]
    [Arguments("xchacha20-poly1305")]
    [Arguments("aes-256-gcm")]
    public async Task OneMadeByHandAsThePlanSays_Opens(string type)
    {
        if (type == "aes-256-gcm" && !Aes256Gcm.IsSupported) return;
        var anna = await Half(Anna);
        var bob = (await Signer(Bob)).PublicKey;
        var layer = Forge(await Inner(Bob, For(anna)), anna, bob, type);

        At(Anna);
        await (await Bare(layer.ToJsonString())).IsSuccess();
        await DecryptOpens("got");

        await Arrives(await Sent(layer, Bob), Anna, "arrived");
        await Opens("arrived");
        await Assert.That(await Read("arrived!encryption.identity.publicKey")).IsEqualTo(bob);
    }

    // rules 3 and 9: closed for Anna's pair, and signed for Carol's
    [Test]
    public async Task SignedForAnotherPair_DoesNotOpen()
    {
        var anna = await Half(Anna);
        var carol = await Half(Carol);
        var bob = (await Signer(Bob)).PublicKey;

        await Refused(Forge(await Inner(Bob, For(carol)), anna, bob));
    }

    // rule 25: the layer says Bob wrote it and the signature inside is Eve's
    [Test]
    public async Task AnInnerSignerOtherThanTheLayerSays_DoesNotOpen()
    {
        var anna = await Half(Anna);
        var bob = (await Signer(Bob)).PublicKey;

        await Refused(Forge(await Inner(Eve, For(anna)), anna, bob));
    }

    [Test]
    public async Task WithNoContract_OrTwo_ItDoesNotOpen()
    {
        var anna = await Half(Anna);
        var carol = await Half(Carol);
        var bob = (await Signer(Bob)).PublicKey;

        await Refused(Forge(await Inner(Bob), anna, bob));
        await Refused(Forge(await Inner(Bob, For(anna), "my own contract"), anna, bob));
        await Refused(Forge(await Inner(Bob, For(anna), For(carol)), anna, bob));
    }

    // Anna wrote for Bob, and Bob closes what was inside again, for Carol: as Anna's it is signed for Bob's pair, and as
    // Bob's it is signed by somebody else
    [Test]
    public async Task WhatWasWrittenForBob_ClosedAgainForCarol_DoesNotOpen()
    {
        var bobs = await Half(Bob);
        var carols = await Half(Carol);
        var anna = (await Signer(Anna)).PublicKey;
        var bob = (await Signer(Bob)).PublicKey;
        var forBob = await Inner(Anna, For(bobs));

        await Refused(Forge(forBob, carols, anna), Carol, Anna);
        await Refused(Forge(forBob, carols, bob), Carol, Bob);
    }

    // a name a friend wrote into what they signed: the signature covers it, and it is dropped
    [Test]
    public async Task ANameAFriendPutIn_IsDropped()
    {
        var anna = await Half(Anna);
        var bob = (await Signer(Bob)).PublicKey;
        var signed = await InnerSigned(Bob, For(anna));
        var record = PLang.Tests.Shared.SignatureExtensions.Record(await signed.AsSigned());
        var named = record.Replace("{\"@schema\":\"data\",", "{\"@schema\":\"data\",\"name\":\"planted\",");
        await Assert.That(named).IsNotEqualTo(record);
        var layer = Forge(await signed.Over(Encoding.UTF8.GetBytes(named)), anna, bob);

        At(Anna);
        var closed = await Bare(layer.ToJsonString());
        var opened = await closed.Decrypt();
        await opened.IsSuccess();
        await Assert.That(opened.Name).IsNotEqualTo("planted");
        await Ctx.Variable.Set("back", opened);
        await Holds("back");

        var read = await _app.type.list.Plang.Decode(await Sent(layer, Bob), Ctx, global::app.View.Out);
        await read.IsSuccess();
        await Assert.That(read.Name).IsNotEqualTo("planted");
    }
}
