namespace app.module.crypto.type.encryption.kind;

/// <summary>
/// A kind of encryption: an algorithm (<c>xchacha20-poly1305</c>, <c>aes-256-gcm</c>) that closes bytes with a key of 32
/// bytes, and opens them only with the same key, nonce and bound bytes. Each does its own math, with no switch over
/// algorithm names.
/// </summary>
[global::app.Attributes.Choice]
public abstract class @this : global::app.type.kind.@this<global::app.module.crypto.type.encryption.@this>
{
    protected @this(string name, global::app.type.@this owner) : base(name, owner) { }

    /// <summary>How many bytes its nonce is.</summary>
    public abstract int Nonce { get; }

    /// <summary>Whether this machine can do it.</summary>
    public virtual bool IsSupported => true;

    /// <summary><paramref name="plain"/> closed with <paramref name="key"/> and <paramref name="nonce"/>, bound to
    /// <paramref name="bound"/>.</summary>
    public abstract byte[] Encrypt(byte[] key, byte[] nonce, byte[] bound, byte[] plain);

    /// <summary>What <see cref="Encrypt"/> closed, open again; null when the key, the nonce, the bound bytes or the closed
    /// ones aren't what they were.</summary>
    public abstract byte[]? Decrypt(byte[] key, byte[] nonce, byte[] bound, byte[] closed);
}
