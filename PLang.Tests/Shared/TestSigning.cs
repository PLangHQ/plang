namespace PLang.Tests.Shared;

/// <summary>
/// Minimal <see cref="global::app.module.signing.code.ISigning"/> mock for the C# test
/// suites — skips the real ed25519 keygen and signing entirely (those dominate test
/// wall-clock now that born-with-context lets the sign path run).
///
/// The identity signs as it always does (the layer, the digest of the Data in the view it is
/// signed in); only the key math is faked, and verify re-hashes as the real verifier does. So a tamper or an edit is refused here as with the real
/// signer (<c>DataHashMismatch</c>). The keys and signature bytes stay faked: a test of those
/// (<c>SignatureInvalid</c>, another identity) constructs a plain <c>app.@this</c> (real Ed25519).
/// Registered as the default <c>ISigning</c> by <see cref="global::PLang.Tests.AppTesting.Testing"/>.
/// </summary>
public sealed class TestSigning : global::app.module.signing.code.ISigning
{
    public string Name => "test-signing";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    public (global::app.module.signing.code.KeyPair? keys, global::app.error.@this? error) GenerateKeyPair()
        // each pair its own public key, as a real keygen's: an identity is its key, so two may not share one
        => (new global::app.module.signing.code.KeyPair(
            System.Buffers.Text.Base64Url.EncodeToString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)),
            "test-private-key"), null);

    // the key math faked: no signature bytes, so nothing a test signs pays for ed25519
    public global::app.type.item.binary.@this Sign(global::app.type.item.binary.@this bytes, global::app.type.item.text.@this secret)
        => new(System.Array.Empty<byte>(), bytes.Type);

    // The crypto is faked, but the Data is read as the real verifier reads it: one that holds no signature is refused, and
    // one whose value is no longer what was signed — re-hashed in the view it was signed in — is refused.
    public async Task<global::app.data.@this<global::app.type.item.@bool.@this>> Verify(global::app.module.signing.verify action)
    {
        var bearer = action.Data == null ? null : await action.Data.Follow(action.Context);
        if (bearer?.Signature is not { } signature)
            return action.Context.Error<global::app.type.item.@bool.@this>(new global::app.error.@this("Data has no signature", "NoSignature", 400));
        var over = signature.Over(bearer);
        if (signature.Hash.Algorithm is not { } kind
            || !(await over.Data.Digest(action.View ?? over.Hashed, kind, action.Context)).DigestEquals(signature.Hash))
            return action.Context.Error<global::app.type.item.@bool.@this>(new global::app.error.@this("Data hash does not match signed hash", "DataHashMismatch", 400));
        return action.Context.Ok<global::app.type.item.@bool.@this>(new global::app.type.item.@bool.@this(true,
            action.Context.App.type.list[typeof(global::app.type.item.@bool.@this)]));
    }
}
