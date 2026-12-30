using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Pair = global::app.module.crypto.type.encryption.key.pair.@this;

namespace PLang.Tests.App.Modules.encryption;

/// <summary>
/// The libsodium that ships makes, closes and opens as <c>xwing-11</c> says, draft-connolly-cfrg-xwing-kem-11, by the
/// three test vectors of its appendix C. A later libsodium keeps the functions' names and may follow a later draft, whose
/// keys look the same: then this is red, and the new draft is a kind of its own.
/// </summary>
public class XWingTests
{
    private const string Library = "libsodium";

    [DllImport(Library)] private static extern int sodium_init();
    [DllImport(Library)] private static extern int crypto_kem_xwing_seed_keypair(byte[] publicKey, byte[] secretKey, byte[] seed);
    [DllImport(Library)] private static extern int crypto_kem_xwing_enc_deterministic(byte[] closed, byte[] shared, byte[] publicKey, byte[] seed);
    [DllImport(Library)] private static extern int crypto_kem_xwing_dec(byte[] shared, byte[] closed, byte[] secretKey);

    // the draft's seed, eseed and ss as they are; its pk (1,216 bytes) and ct (1,120) by their SHA-256
    [Test]
    [Arguments("7f9c2ba4e88f827d616045507605853ed73b8093f6efbc88eb1a6eacfa66ef26",
        "3cb1eea988004b93103cfb0aeefd2a686e01fa4a58e8a3639ca8a1e3f9ae57e235b8cc873c23dc62b8d260169afa2f75ab916a58d974918835d25e6a435085b2",
        "2e816deebcd76c5c80d0cd2d174478871658e8e2ff42bc9d4a6e486372e856bb",
        "17cd532d657e44c897ca6583e548a5424fc70bf54f99515a4d2bcf99e3469f33",
        "d2df0522128f09dd8e2c92b1e905c793d8f57a54c3da25861f10bf4ca613e384")]
    [Arguments("badfd6dfaac359a5efbb7bcc4b59d538df9a04302e10c8bc1cbf1a0b3a5120ea",
        "17cda7cfad765f5623474d368ccca8af0007cd9f5e4c849f167a580b14aabdefaee7eef47cb0fca9767be1fda69419dfb927e9df07348b196691abaeb580b32d",
        "c42ba5f8430d7d2c83739338203819f090e8303ce9c8b02107c272bfa5376916",
        "1661ea86d608a1924ba30840cb0a65f13ae051e3aec9cf0f064efc0bc92f2154",
        "f2e86241c64d60f6649fbc6c5b7d17180b780a3f34355e64a85749949c45f150")]
    [Arguments("ef58538b8d23f87732ea63b02b4fa0f4873360e2841928cd60dd4cee8cc0d4c9",
        "22a96188d032675c8ac850933c7aff1533b94c834adbb69c6115bad4692d8619f90b0cdf8a7b9c264029ac185b70b83f2801f2f4b3f70c593ea3aeeb613a7f1b",
        "6b080d6b84f095342092fa7a22423e58bd681397ad0ef00eac92bd254db4fa95",
        "d3ca5578500344b5896cffc4fd740c9311946b82951df155e6fd86a7966b43c6",
        "953f7f4e8c5b5049bdc771d1dffada0dd961477d1a2ae0988baa7ea6898d893f")]
    public async Task TheShippedLibsodium_FollowsTheDraftsVectors(string seed, string eseed, string pk, string ct, string ss)
    {
        byte[] publicKey = new byte[1216], secret = new byte[32], closed = new byte[1120], shared = new byte[32], opened = new byte[32];
        await Assert.That(sodium_init()).IsGreaterThanOrEqualTo(0);

        await Assert.That(crypto_kem_xwing_seed_keypair(publicKey, secret, System.Convert.FromHexString(seed))).IsEqualTo(0);
        await Assert.That(crypto_kem_xwing_enc_deterministic(closed, shared, publicKey, System.Convert.FromHexString(eseed))).IsEqualTo(0);
        await Assert.That(crypto_kem_xwing_dec(opened, closed, secret)).IsEqualTo(0);

        await Assert.That(Hex(secret)).IsEqualTo(seed);
        await Assert.That(Hex(SHA256.HashData(publicKey))).IsEqualTo(pk);
        await Assert.That(Hex(SHA256.HashData(closed))).IsEqualTo(ct);
        await Assert.That(Hex(shared)).IsEqualTo(ss);
        await Assert.That(Hex(opened)).IsEqualTo(ss);

        // the app's own pair opens the draft's ciphertext, and what it closes for the draft's key is opened by libsodium
        await Assert.That(Hex(new Pair([], secret).Decrypt(closed)!)).IsEqualTo(ss);
        var (ciphertext, made) = new Pair(publicKey, []).Encrypt()!.Value;
        await Assert.That(crypto_kem_xwing_dec(opened, ciphertext, secret)).IsEqualTo(0);
        await Assert.That(Hex(opened)).IsEqualTo(Hex(made));
        await Assert.That(Hex(made)).IsNotEqualTo(ss);
    }

    [Test]
    public async Task HalvesOfAnotherLength_AreRefused()
    {
        var pair = new Pair();
        await Assert.That(new Pair(pair.PublicKey[..^1], []).Encrypt()).IsNull();
        await Assert.That(new Pair([], pair.Secret[..^1]).Decrypt(new byte[1120])).IsNull();
        await Assert.That(pair.Decrypt(new byte[1119])).IsNull();
    }

    // the kind a new key says it is
    [Test]
    public async Task APair_SaysItIsThatDraft()
        => await Assert.That(global::app.module.crypto.type.encryption.key.pair.@this.Algorithm).IsEqualTo("xwing-11");

    private static string Hex(byte[] bytes) => System.Convert.ToHexStringLower(bytes);
}
