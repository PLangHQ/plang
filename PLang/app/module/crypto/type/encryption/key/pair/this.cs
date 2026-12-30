using System.Runtime.InteropServices;

namespace app.module.crypto.type.encryption.key.pair;

/// <summary>
/// An X-Wing pair (ML-KEM-768 and X25519), its math libsodium's: the public half a friend closes with, and the secret half
/// this app opens with.
/// </summary>
internal sealed class @this
{
    /// <summary>The draft of X-Wing libsodium's <c>crypto_kem_xwing_*</c> follows, byte for byte. A later draft is another
    /// one, whose keys look the same and don't fit these.</summary>
    internal const string Algorithm = "xwing-11";

    /// <summary>How many bytes its public half is.</summary>
    internal const int Size = 1216;

    /// <summary>How many bytes the ciphertext is.</summary>
    internal const int CiphertextLength = 1120;

    // how many bytes the secret both sides come to is
    private const int SharedLength = 32;

    private const string Library = "libsodium";

    [DllImport(Library)] private static extern int sodium_init();
    [DllImport(Library)] private static extern nuint crypto_kem_xwing_publickeybytes();
    [DllImport(Library)] private static extern nuint crypto_kem_xwing_secretkeybytes();
    [DllImport(Library)] private static extern int crypto_kem_xwing_keypair(byte[] publicKey, byte[] secretKey);
    [DllImport(Library)] private static extern int crypto_kem_xwing_enc(byte[] ciphertext, byte[] shared, byte[] publicKey);
    [DllImport(Library)] private static extern int crypto_kem_xwing_dec(byte[] shared, byte[] ciphertext, byte[] secretKey);

    /// <summary>A pair made now, from the machine's own randomness.</summary>
    internal @this() : this(new byte[crypto_kem_xwing_publickeybytes()], new byte[crypto_kem_xwing_secretkeybytes()])
    {
        if (crypto_kem_xwing_keypair(PublicKey, Secret) != 0)
            throw new System.InvalidOperationException("libsodium made no X-Wing pair");
    }

    /// <summary>The pair of these halves. One that only closes has no <paramref name="secret"/>, and one that only opens no
    /// <paramref name="publicKey"/>: an empty one.</summary>
    internal @this(byte[] publicKey, byte[] secret)
    {
        // answers 1 when it is ready already; its random bytes are safe to ask for from any thread only after it
        if (sodium_init() < 0) throw new System.InvalidOperationException("libsodium didn't start, so no key can be used");
        PublicKey = publicKey;
        Secret = secret;
    }

    /// <summary>The public half.</summary>
    internal byte[] PublicKey { get; }

    /// <summary>The secret half.</summary>
    internal byte[] Secret { get; }

    /// <summary>A new secret for the one who holds the pair, and the ciphertext they get it from; null when the public half is
    /// one X-Wing refuses.</summary>
    internal (byte[] ciphertext, byte[] shared)? Encrypt()
    {
        if (PublicKey.Length != (int)crypto_kem_xwing_publickeybytes()) return null;
        byte[] ciphertext = new byte[CiphertextLength], shared = new byte[SharedLength];
        return crypto_kem_xwing_enc(ciphertext, shared, PublicKey) == 0 ? (ciphertext, shared) : null;
    }

    /// <summary>The secret <paramref name="ciphertext"/> was made with, when it was made for this pair; for another pair's
    /// it is another secret, and nothing here says so. Null when X-Wing refuses it.</summary>
    internal byte[]? Decrypt(byte[] ciphertext)
    {
        if (ciphertext.Length != CiphertextLength || Secret.Length != (int)crypto_kem_xwing_secretkeybytes()) return null;
        var shared = new byte[SharedLength];
        return crypto_kem_xwing_dec(shared, ciphertext, Secret) == 0 ? shared : null;
    }
}
