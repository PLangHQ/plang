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

    /// <summary>Whether <paramref name="signature"/> is the key <paramref name="identity"/>'s signature over
    /// <paramref name="bytes"/> — the math alone: what was signed, when, and whether it still holds are the signature's.
    /// A key or signature that isn't one of this algorithm's is no signature (false). The answer is the algorithm's own,
    /// as its library gives it: the math holds no context to make a plang value with.</summary>
    bool Verify(global::app.type.item.binary.@this bytes, global::app.type.item.binary.@this signature,
        global::app.type.item.text.@this identity);
}
