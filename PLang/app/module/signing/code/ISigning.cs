using app.module.code;

namespace app.module.signing.code;

/// <summary>
/// Provider that owns the full signing/verification pipeline.
/// Default: Ed25519. Swappable for cloud KMS, hardware tokens, etc.
/// </summary>
public interface ISigning : IKey
{
    /// <summary>Signs as <paramref name="identity"/>, with its private key: hash, build the signature, sign. The signer is
    /// handed the identity and never looks up where keys are kept.</summary>
    Task<data.@this> Sign(sign action, global::app.module.identity.Identity identity);

    /// <summary>Full verification pipeline: type check, timeout, nonce, contracts, hash, verify.</summary>
    Task<data.@this<global::app.type.item.@bool.@this>> Verify(verify action);
}
