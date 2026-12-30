using System.Runtime.InteropServices;

namespace app.module.crypto.type.encryption.key.pair;

/// <summary>
/// A new X-Wing pair (ML-KEM-768 and X25519), made by libsodium from the machine's own randomness: the public half a
/// friend closes with, and the secret this app opens with.
/// </summary>
internal sealed class @this
{
    /// <summary>The draft of X-Wing libsodium's <c>crypto_kem_xwing_*</c> follows, byte for byte. A later draft is another
    /// one, whose keys look the same and don't fit these.</summary>
    internal const string Algorithm = "xwing-11";

    /// <summary>How many bytes its public half is.</summary>
    internal const int Size = 1216;

    private const string Library = "libsodium";

    [DllImport(Library)] private static extern int sodium_init();
    [DllImport(Library)] private static extern nuint crypto_kem_xwing_publickeybytes();
    [DllImport(Library)] private static extern nuint crypto_kem_xwing_secretkeybytes();
    [DllImport(Library)] private static extern int crypto_kem_xwing_keypair(byte[] publicKey, byte[] secretKey);

    /// <summary>A pair made now.</summary>
    internal @this()
    {
        // answers 1 when it is ready already; its random bytes are safe to ask for from any thread only after it
        if (sodium_init() < 0) throw new System.InvalidOperationException("libsodium didn't start, so no key can be made");
        PublicKey = new byte[crypto_kem_xwing_publickeybytes()];
        Secret = new byte[crypto_kem_xwing_secretkeybytes()];
        if (crypto_kem_xwing_keypair(PublicKey, Secret) != 0)
            throw new System.InvalidOperationException("libsodium made no X-Wing pair");
    }

    /// <summary>The public half.</summary>
    internal byte[] PublicKey { get; }

    /// <summary>The secret half.</summary>
    internal byte[] Secret { get; }
}
