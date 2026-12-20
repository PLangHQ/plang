using app.module.code;

namespace app.module.signing.code;

/// <summary>
/// A signing algorithm's math. Default: Ed25519. Swappable for another algorithm; who signs is an identity, which holds
/// its key and asks this for the math alone.
/// </summary>
public interface ISigning : IKey
{
    /// <summary>The signature over <paramref name="bytes"/> by the private key <paramref name="secret"/> — the math alone:
    /// what is signed and by whom is the identity's.</summary>
    global::app.type.item.binary.@this Sign(global::app.type.item.binary.@this bytes, global::app.type.item.text.@this secret);

    /// <summary>Full verification pipeline: type check, timeout, nonce, contracts, hash, verify.</summary>
    Task<data.@this<global::app.type.item.@bool.@this>> Verify(verify action);
}
