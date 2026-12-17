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
    public Task<app.data.@this> Sign(sign action, app.module.identity.Identity identity)
        => new Ed25519().Sign(action, identity);

    public Task<app.data.@this<global::app.type.item.@bool.@this>> Verify(verify action)
        => new Ed25519().Verify(action);
}
