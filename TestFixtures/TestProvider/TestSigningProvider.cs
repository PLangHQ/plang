using app.module.code;
using app.module.signing;
using app.module.signing.code;

namespace TestProvider;

/// <summary>
/// A minimal ISigning for testing the provider load action.
/// Must have a parameterless constructor and implement ISigning.
/// </summary>
public class TestSigningProvider : ISigning
{
    public string Name => "test-signing";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    public (KeyPair? keys, app.error.@this? error) GenerateKeyPair()
        => (new KeyPair("testPub", "testPriv"), null);

    // signs and verifies as the built-in does: an app whose default this is still signs what it takes (its snapshots)
    public global::app.type.item.binary.@this Sign(global::app.type.item.binary.@this bytes, global::app.type.item.text.@this secret)
        => new Ed25519().Sign(bytes, secret);

    public bool Verify(global::app.type.item.binary.@this bytes, global::app.type.item.binary.@this signature,
        global::app.type.item.text.@this identity)
        => new Ed25519().Verify(bytes, signature, identity);
}
