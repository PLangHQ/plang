namespace PLang.Tests.Shared;

/// <summary>
/// Minimal <see cref="global::app.module.signing.code.ISigning"/> mock for the C# test
/// suites — skips the real ed25519 keygen and signing entirely (those dominate test
/// wall-clock now that born-with-context lets the sign path run).
///
/// The identity signs as it always does (the layer, the digest of the Data in the view it is
/// signed in); only the key math is faked, and the signature's own check re-hashes as it always does. So a tamper or an edit is refused here as with the real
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

    // the key math faked too: every signature holds as math, and the signature's own check (its time, the hash of its
    // Data, its nonce) still refuses a tamper or an edit as it does with the real signer
    public bool Verify(global::app.type.item.binary.@this bytes, global::app.type.item.binary.@this signature,
        global::app.type.item.text.@this identity) => true;
}
