using NSec.Cryptography;

namespace app.module.crypto.type.encryption.kind.aes256gcm;

/// <summary>AES-256-GCM, as NSec does it: only on a processor that has AES of its own.</summary>
public sealed class @this : kind.@this
{
    public @this(global::app.type.@this owner) : base("aes-256-gcm", owner) { }

    // 96 bits, as the algorithm says; asked of NSec, it would throw where the processor can't do it
    public override int Nonce => 12;

    public override bool IsSupported => Aes256Gcm.IsSupported;

    public override byte[] Encrypt(byte[] key, byte[] nonce, byte[] bound, byte[] plain)
    {
        using var held = NSec.Cryptography.Key.Import(AeadAlgorithm.Aes256Gcm, key, KeyBlobFormat.RawSymmetricKey);
        return AeadAlgorithm.Aes256Gcm.Encrypt(held, nonce, bound, plain);
    }

    public override byte[]? Decrypt(byte[] key, byte[] nonce, byte[] bound, byte[] closed)
    {
        using var held = NSec.Cryptography.Key.Import(AeadAlgorithm.Aes256Gcm, key, KeyBlobFormat.RawSymmetricKey);
        return AeadAlgorithm.Aes256Gcm.Decrypt(held, nonce, bound, closed);
    }
}
