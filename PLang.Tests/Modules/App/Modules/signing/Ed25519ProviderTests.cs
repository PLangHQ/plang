using System.Text;
using app.type.item.variable;
using app.module.code;
using app.module.signing.code;
using app.module.signing;

namespace PLang.Tests.App.Modules.signing;

/// <summary>
/// Direct Ed25519 tests — no engine needed.
/// Tests key generation, signing, and verification at the provider level.
/// </summary>
public class Ed25519ProviderTests : System.IAsyncDisposable
{
    // an identity signs with its app's default math: here the real ed25519, the one these tests are of
    private readonly global::app.@this app = Ed25519Default(global::PLang.Tests.Parent.App("/app").Testing());

    private static global::app.@this Ed25519Default(global::app.@this app)
    {
        app.Code.SetDefault<ISigning>("ed25519");
        return app;
    }
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await app.DisposeAsync();

    private readonly Ed25519 _provider = new();

    #region Identity & Interfaces

    [Test]
    public async Task Name_ReturnsEd25519()
    {
        await Assert.That(_provider.Name).IsEqualTo("ed25519");
    }

    [Test]
    public async Task ImplementsISigningProviderAndIKeyProvider()
    {
        await Assert.That(_provider is ISigning).IsTrue();
        await Assert.That(_provider is IKey).IsTrue();
    }

    #endregion

    #region Key Generation

    [Test]
    public async Task GenerateKeyPair_ReturnsBase64Keys()
    {
        var kp = _provider.GenerateKeyPair().keys!;

        // Should not throw — valid base64
        var pubBytes = System.Buffers.Text.Base64Url.DecodeFromChars(kp.PublicKey);
        var privBytes = Convert.FromBase64String(kp.PrivateKey);

        await Assert.That(pubBytes.Length).IsGreaterThan(0);
        await Assert.That(privBytes.Length).IsGreaterThan(0);
    }

    // %Identity% is a public key: written URL-safe, it is a path segment, a URL part or a file name as it is.
    [Test]
    public async Task GenerateKeyPair_PublicKeyIsUrlSafe()
    {
        for (var i = 0; i < 20; i++)
        {
            var kp = _provider.GenerateKeyPair().keys!;
            await Assert.That(kp.PublicKey.IndexOfAny(['+', '/', '='])).IsEqualTo(-1).Because(kp.PublicKey);
        }
    }

    [Test]
    public async Task GenerateKeyPair_PublicKeyIs32Bytes()
    {
        var kp = _provider.GenerateKeyPair().keys!;
        var pubBytes = System.Buffers.Text.Base64Url.DecodeFromChars(kp.PublicKey);

        await Assert.That(pubBytes.Length).IsEqualTo(32);
    }

    [Test]
    public async Task GenerateKeyPair_PrivateKeyIs32Bytes()
    {
        var kp = _provider.GenerateKeyPair().keys!;
        var privBytes = Convert.FromBase64String(kp.PrivateKey);

        await Assert.That(privBytes.Length).IsEqualTo(32);
    }

    [Test]
    public async Task GenerateKeyPair_NonDeterministic()
    {
        var kp1 = _provider.GenerateKeyPair().keys!;
        var kp2 = _provider.GenerateKeyPair().keys!;

        await Assert.That(kp1.PublicKey).IsNotEqualTo(kp2.PublicKey);
        await Assert.That(kp1.PrivateKey).IsNotEqualTo(kp2.PrivateKey);
    }

    #endregion

    // Sign and Verify are the pipeline: the signer is handed the identity, which holds its private key in memory; verify
    // re-hashes the Data and checks the signature over its signing bytes. A failure is the answer's error, never a throw.
    private global::app.actor.context.@this Ctx => app.actor.list.User.Context;

    // an identity holding the pair's private key (or another key text), as one just made does
    private global::app.module.identity.Identity Identity(KeyPair kp, string? privateKey = null)
        => new("k", Ctx.Secret(privateKey ?? kp.PrivateKey), app.type.list[typeof(global::app.module.identity.Identity)]) { PublicKey = kp.PublicKey };

    private async Task<global::app.data.@this> Signed(KeyPair kp, string payload = "payload")
        => await Identity(kp).Sign(new global::app.data.@this("x", Ctx.Text(payload), context: Ctx), null, null, null, Ctx);

    // The signed Data as it arrives — written to plang's own store and read back through plang's Decode, the door that
    // checks the signature its read set — then verified: a read that refuses it is the answer.
    private async Task<global::app.data.@this> Verified(global::app.data.@this signed)
    {
        var plang = app.type.list.Mime("application/plang");
        using var wire = new System.IO.MemoryStream();
        await (await plang.Encode(wire, signed, Ctx, global::app.View.Store)).IsSuccess();
        var arrived = await plang.Decode(wire.ToArray(), Ctx, global::app.View.Store);
        if (!arrived.Success) return arrived;
        return await new global::app.goal.step.action.composed.@this(new verify(Ctx) { Data = arrived }, Ctx).Start(Ctx);
    }

    // A copy of a signed Data as it arrives from plang's own store, its signature with one field swapped (or none) — checked
    // at its open, as an arrival is.
    private global::app.data.@this Rebuilt(global::app.data.@this signed,
        string? nonce = null, string? identity = null, global::app.type.item.binary.@this? signature = null)
    {
        var s = signed.Signature!.First;
        var copy = signed.Copy();
        copy.Signature = new global::app.type.item.signature.list.@this(
            new global::app.type.item.signature.@this(s.Type, s.Data, s.Algorithm,
            nonce == null ? s.Nonce : Ctx.Text(nonce), s.Created,
            identity == null ? s.Identity : global::app.module.identity.Identity.Create(identity, app.type.list[typeof(global::app.module.identity.Identity)])!,
            s.Hash, signature ?? s.Signature, s.Expires, s.Contract, new global::app.type.item.signature.@this.Arrival(global::app.View.Store, null),
            record: global::PLang.Tests.Shared.SignatureExtensions.Recorded(signed)));
        return copy;
    }

    #region Sign

    [Test]
    public async Task Sign_ProducesNonEmpty64ByteSignature()
    {
        var kp = _provider.GenerateKeyPair().keys!;
        var signed = await Signed(kp);
        await signed.IsSuccess();
        var signature = signed.Signature!.First.Signature.Value;

        await Assert.That(signature.Length).IsEqualTo(64);
        await Assert.That(signature.Any(b => b != 0)).IsTrue();
        await Assert.That(signed.Signature.First.Identity.ToString()).IsEqualTo(kp.PublicKey);
    }

    [Test]
    public async Task Sign_DifferentData_DifferentSignatures()
    {
        var kp = _provider.GenerateKeyPair().keys!;
        var sig1 = (await Signed(kp, "one")).Signature!.First.Signature.Value;
        var sig2 = (await Signed(kp, "two")).Signature!.First.Signature.Value;

        await Assert.That(sig1.SequenceEqual(sig2)).IsFalse();
    }

    [Test]
    public async Task Sign_InvalidBase64PrivateKey_IsASigningError()
    {
        var kp = _provider.GenerateKeyPair().keys!;
        var signed = await Identity(kp, "not-valid-base64!!!").Sign(
            new global::app.data.@this("x", Ctx.Text("payload"), context: Ctx), null, null, null, Ctx);

        await signed.IsFailure();
        await Assert.That(signed.Error!.Key).IsEqualTo("SigningError");
    }

    #endregion

    #region Verify

    [Test]
    public async Task Verify_RoundTrip_ReturnsTrue()
    {
        var kp = _provider.GenerateKeyPair().keys!;
        await (await Verified(Rebuilt(await Signed(kp)))).IsSuccess();
    }

    [Test]
    public async Task Verify_WrongData_ReturnsFalse()
    {
        var kp = _provider.GenerateKeyPair().keys!;
        // Same signature bytes but different signing payload (changed nonce) — no longer matches.
        var tampered = Rebuilt(await Signed(kp), nonce: "nonce-CHANGED");
        var verified = await Verified(tampered);
        await Assert.That(verified.Error?.Key).IsEqualTo("SignatureInvalid");
    }

    [Test]
    public async Task Verify_WrongPublicKey_ReturnsFalse()
    {
        var kp1 = _provider.GenerateKeyPair().keys!;
        var kp2 = _provider.GenerateKeyPair().keys!;
        var wrongIdentity = Rebuilt(await Signed(kp1), identity: kp2.PublicKey);
        await Assert.That((await Verified(wrongIdentity)).Error?.Key).IsEqualTo("SignatureInvalid");
    }

    [Test]
    public async Task Verify_TamperedSignature_ReturnsFalse()
    {
        var kp = _provider.GenerateKeyPair().keys!;
        var signed = await Signed(kp);
        var bytes = (byte[])signed.Signature!.First.Signature.Value.Clone();
        bytes[0] ^= 0xFF;
        var tampered = Rebuilt(signed, signature: new global::app.type.item.binary.@this(bytes, app.type.list[typeof(global::app.type.item.binary.@this)]));
        await Assert.That((await Verified(tampered)).Error?.Key).IsEqualTo("SignatureInvalid");
    }

    [Test]
    public async Task Verify_AnUnreadablePublicKey_IsRefused()
    {
        var kp = _provider.GenerateKeyPair().keys!;
        var unreadable = Rebuilt(await Signed(kp), identity: "not-valid-base64!!!");
        await Assert.That((await Verified(unreadable)).Error?.Key).IsEqualTo("SignatureInvalid");
    }

    #endregion

    // (Removed Config_Default* — signing.Config dissolved. Provider selection is the [Code]
    // mechanism; the 300000ms freshness default is now verify's [Default(300_000)], resolved by
    // the setting cascade and exercised by the freshness tests above.)
}
