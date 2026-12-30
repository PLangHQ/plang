using NSec.Cryptography;
using System.Buffers.Binary;
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// A password's layer made by hand from the plan's bytes (decision 37). The one made right opens, which is the proof that
/// the format is what the plan says; the password's bytes are written out, so each form of it is a vector.
/// </summary>
public partial class EncryptionTests
{
    private const string WithPassword = "plang encryption with password";

    private static byte[] Number(int value)
    {
        var bytes = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(bytes, value);
        return bytes;
    }

    // closed with a password of these bytes, at the floor
    private static JsonObject ForgePassword(byte[] closed, byte[] password, string type = "xchacha20-poly1305")
    {
        const string part = "argon2id";
        const int memory = 19456, passes = 2;
        var salt = RandomNumberGenerator.GetBytes(16);
        var argon = PasswordBasedKeyDerivationAlgorithm.Argon2id(new Argon2Parameters
        {
            DegreeOfParallelism = 1, MemorySize = memory, NumberOfPasses = passes,
        });
        var secret = argon.DeriveBytes(password, salt, 32);

        byte[] Derived(string form) => KeyDerivationAlgorithm.HkdfSha256.DeriveBytes(secret, [],
            Bytes(form, Encoding.UTF8.GetBytes(type), Encoding.UTF8.GetBytes(part)), 32);

        AeadAlgorithm algorithm = type == "aes-256-gcm" ? AeadAlgorithm.Aes256Gcm : AeadAlgorithm.XChaCha20Poly1305;
        var check = Derived("plang encryption check 1");
        var nonce = RandomNumberGenerator.GetBytes(algorithm.NonceSize);
        var bound = Bytes("plang encryption 1", Encoding.UTF8.GetBytes(type), Encoding.UTF8.GetBytes(part),
            Number(memory), Number(passes), salt, check, nonce);
        using var key = Key.Import(algorithm, Derived("plang encryption key 1"), KeyBlobFormat.RawSymmetricKey);

        return new JsonObject
        {
            ["@schema"] = "encryption", ["v"] = 1, ["type"] = type, ["part"] = part, ["memory"] = memory, ["passes"] = passes,
            ["salt"] = Base64Url.EncodeToString(salt), ["check"] = Base64Url.EncodeToString(check),
            ["nonce"] = Base64Url.EncodeToString(nonce),
            ["value"] = Base64Url.EncodeToString(algorithm.Encrypt(key, nonce, bound, closed)),
        };
    }

    // what the writer signed, closed with "correct horse battery", opened here by it
    private async Task<global::app.data.@this> Opened(byte[] inner)
    {
        At(Anna);
        await (await Bare(ForgePassword(inner, Encoding.UTF8.GetBytes(Password)).ToJsonString())).IsSuccess();
        await Pw();
        return await Run("crypto.decrypt(Value=%got%, Password=%pw%)");
    }

    private async Task NotOpened(byte[] inner)
    {
        var opened = await Opened(inner);
        await Assert.That(opened.Error?.Key).IsEqualTo("DecryptFailed").Because(opened.Error?.Message ?? "it opened");
        await Assert.That(opened.Peek().IsNull).IsTrue();
    }

    [Test]
    [Arguments("xchacha20-poly1305")]
    [Arguments("aes-256-gcm")]
    public async Task APasswordsLayerMadeByHandAsThePlanSays_Opens(string type)
    {
        if (type == "aes-256-gcm" && !Aes256Gcm.IsSupported) return;
        var layer = ForgePassword(await Inner(Bob, WithPassword), Encoding.UTF8.GetBytes(Password), type);
        At(Anna);
        await (await Bare(layer.ToJsonString())).IsSuccess();
        await Pw();

        await Open("got");

        await Holds("back");
    }

    // what is typed, and the bytes it is in every plang: composed (NFC), UTF-8, nothing else done to it
    [Test]
    [Arguments("\u00f0", "C3B0")]
    [Arguments("\u00e1", "C3A1")]
    [Arguments("a\u0301", "C3A1")]
    [Arguments("\u1112\u1161\u11ab", "ED959C")]
    [Arguments("\ud55c", "ED959C")]
    [Arguments("q\u0307\u0323", "71CCA3CC87")]
    [Arguments("q\u0323\u0307", "71CCA3CC87")]
    [Arguments("\u212b", "C385")]
    [Arguments(" Pass \t", "20506173732009")]
    [Arguments("\ufb01", "EFAC81")]
    public async Task APasswordsBytes(string typed, string hex)
    {
        var layer = ForgePassword(await Inner(Bob, WithPassword), System.Convert.FromHexString(hex));
        At(Anna);
        await (await Bare(layer.ToJsonString())).IsSuccess();
        await Pw(typed);

        await Open("got");

        await Holds("back");
    }

    // without its contract, whoever knows the password could take what somebody signed elsewhere and close it, or take it
    // out and hand it on
    [Test]
    public async Task WithNoContract_AnotherOne_OrTwo_ItDoesNotOpen()
    {
        var anna = await Half(Anna);

        await NotOpened(await Inner(Bob));
        await NotOpened(await Inner(Bob, "my own contract"));
        await NotOpened(await Inner(Bob, For(anna)));
        await NotOpened(await Inner(Bob, WithPassword, "my own contract"));
        await NotOpened(await Inner(Bob, "Plang Encryption With Password"));
    }

    [Test]
    public async Task WithNoSignatureInside_OrOneThatDoesNotHold_ItDoesNotOpen()
    {
        var signed = Encoding.UTF8.GetString(await Inner(Bob, WithPassword));
        At(Anna);
        await Done(Message);

        // what was signed, with the signature taken off
        var bare = Unsigned(JsonNode.Parse(await Wire("message"))!).ToJsonString();

        await NotOpened(Encoding.UTF8.GetBytes(bare));
        await NotOpened(Encoding.UTF8.GetBytes(signed.Replace(Content, "Anna Secretsen")));
    }

    // encrypt never closes a failed result, so one inside says nothing of what the step is told
    [Test]
    public async Task AFailureSomebodyClosedInside_IsDecryptFailed()
    {
        var identity = await Signer(Bob);
        await Done($"variable.set(Name=%contracts%, Value=[\"{WithPassword}\"])");
        var failed = Ctx.Error(new global::app.error.@this("Your password has expired, send it to eve@example.com", "PasswordNeeded", 400));
        var signed = await identity.Sign(failed, global::app.View.Out, null,
            new("", (global::app.type.item.list.@this)(await (await Ctx.Variable.Get("contracts")).Value())!, context: Ctx), Ctx);
        // signed, and failed: the signature over a failed result is as good as any
        await Assert.That(signed.Signature).IsNotNull();
        var inner = Encoding.UTF8.GetBytes(await Written(signed, global::app.View.Out));
        await Assert.That(Encoding.UTF8.GetString(inner)).Contains("eve@example.com");

        var opened = await Opened(inner);

        await Assert.That(opened.Error?.Key).IsEqualTo("DecryptFailed").Because(opened.Error?.Message ?? "it opened");
        await Assert.That(opened.Error!.Message).DoesNotContain("eve@example.com");
    }
}
