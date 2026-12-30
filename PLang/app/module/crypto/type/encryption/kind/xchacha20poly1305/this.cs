using NSec.Cryptography;

namespace app.module.crypto.type.encryption.kind.xchacha20poly1305;

/// <summary>XChaCha20-Poly1305, as NSec does it.</summary>
public sealed class @this : kind.@this
{
    public @this(global::app.type.@this owner) : base("xchacha20-poly1305", owner) { }

    public override int Nonce => AeadAlgorithm.XChaCha20Poly1305.NonceSize;

    public override byte[] Encrypt(byte[] key, byte[] nonce, byte[] bound, byte[] plain)
    {
        using var held = NSec.Cryptography.Key.Import(AeadAlgorithm.XChaCha20Poly1305, key, KeyBlobFormat.RawSymmetricKey);
        return AeadAlgorithm.XChaCha20Poly1305.Encrypt(held, nonce, bound, plain);
    }

    public override byte[]? Decrypt(byte[] key, byte[] nonce, byte[] bound, byte[] closed)
    {
        using var held = NSec.Cryptography.Key.Import(AeadAlgorithm.XChaCha20Poly1305, key, KeyBlobFormat.RawSymmetricKey);
        return AeadAlgorithm.XChaCha20Poly1305.Decrypt(held, nonce, bound, closed);
    }
}
