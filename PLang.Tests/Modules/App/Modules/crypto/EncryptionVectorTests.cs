using NSec.Cryptography;
using System.Text;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// The NSec that ships does the math as published: XChaCha20-Poly1305 (draft-irtf-cfrg-xchacha, A.3.1), AES-256-GCM (the
/// GCM specification's test case 16) and HKDF-SHA256 (RFC 5869, test case 1). A package that moved and answered other
/// bytes would leave every value closed before it unopenable.
/// </summary>
public class EncryptionVectorTests
{
    private static byte[] Hex(string hex) => System.Convert.FromHexString(hex);

    private static async Task Closes(AeadAlgorithm algorithm, string key, string nonce, string aad, byte[] plain, string closed)
    {
        using var held = Key.Import(algorithm, Hex(key), KeyBlobFormat.RawSymmetricKey);

        var answer = algorithm.Encrypt(held, Hex(nonce), Hex(aad), plain);

        await Assert.That(System.Convert.ToHexStringLower(answer)).IsEqualTo(closed);
        await Assert.That(algorithm.Decrypt(held, Hex(nonce), Hex(aad), answer)).IsEquivalentTo(plain);
    }

    [Test]
    public async Task XChaCha20Poly1305_AsPublished()
        => await Closes(AeadAlgorithm.XChaCha20Poly1305,
            "808182838485868788898a8b8c8d8e8f909192939495969798999a9b9c9d9e9f",
            "404142434445464748494a4b4c4d4e4f5051525354555657",
            "50515253c0c1c2c3c4c5c6c7",
            Encoding.ASCII.GetBytes("Ladies and Gentlemen of the class of '99: If I could offer you only one tip for the future, sunscreen would be it."),
            "bd6d179d3e83d43b9576579493c0e939572a1700252bfaccbed2902c21396cbb731c7f1b0b4aa6440bf3a82f4eda7e39ae64c6708c54c216cb96b72e1213b4522f8c9ba40db5d945b11b69b982c1bb9e3f3fac2bc369488f76b2383565d3fff921f9664c97637da9768812f615c68b13b52e"
            + "c0875924c1c7987947deafd8780acf49");

    [Test]
    public async Task Aes256Gcm_AsPublished()
    {
        if (!Aes256Gcm.IsSupported) return; // a processor with no AES of its own

        await Closes(AeadAlgorithm.Aes256Gcm,
            "feffe9928665731c6d6a8f9467308308feffe9928665731c6d6a8f9467308308",
            "cafebabefacedbaddecaf888",
            "feedfacedeadbeeffeedfacedeadbeefabaddad2",
            Hex("d9313225f88406e5a55909c5aff5269a86a7a9531534f7da2e4c303d8a318a721c3c0c95956809532fcf0e2449a6b525b16aedf5aa0de657ba637b39"),
            "522dc1f099567d07f47f37a32a84427d643a8cdcbfe5c0c97598a2bd2555d1aa8cb08e48590dbb3da7b08b1056828838c5f61e6393ba7a0abcc9f662"
            + "76fc6ece0f4e1768cddf8853bb2d551b");
    }

    [Test]
    public async Task HkdfSha256_AsPublished()
    {
        var derived = KeyDerivationAlgorithm.HkdfSha256.DeriveBytes(Hex("0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b"),
            Hex("000102030405060708090a0b0c"), Hex("f0f1f2f3f4f5f6f7f8f9"), 42);

        await Assert.That(System.Convert.ToHexStringLower(derived))
            .IsEqualTo("3cb25f25faacd57a90434f64d0362f2a2d2d0a90cf1a5a4c5db02d56ecc4c5bf34007208d5b887185865");
    }
}
