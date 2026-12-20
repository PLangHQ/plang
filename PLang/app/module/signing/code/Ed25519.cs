using System.Security.Cryptography;
using NSec.Cryptography;
using app.error;
using app.module.code;
using app.module.crypto;
using app.module.identity;

namespace app.module.signing.code;

/// <summary>
/// Ed25519 signing provider. Owns the full signing/verification pipeline.
/// Low-level crypto via NSec. High-level pipeline builds Signature objects.
/// </summary>
public class Ed25519 : ISigning
{
    public string Name => "ed25519";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    // --- Low-level crypto ---

    public (KeyPair? keys, global::app.error.@this? error) GenerateKeyPair()
    {
        try
        {
            var algorithm = SignatureAlgorithm.Ed25519;

            using var key = Key.Create(algorithm, new KeyCreationParameters
            {
                ExportPolicy = KeyExportPolicies.AllowPlaintextExport
            });

            var publicKeyBytes = key.Export(KeyBlobFormat.RawPublicKey);
            var privateKeyBytes = key.Export(KeyBlobFormat.RawPrivateKey);

            // A public key is written URL-safe (- and _, no =): it is %Identity%, used as it is as a path
            // segment, a URL part or a file name.
            return (new KeyPair(
                System.Buffers.Text.Base64Url.EncodeToString(publicKeyBytes),
                Convert.ToBase64String(privateKeyBytes)), null);
        }
        catch (Exception ex)
        {
            return (null, ActionError.FromException(ex, "KeyGenerationError", 500));
        }
    }

    // Low-level crypto primitives: no context (a shared provider serves every actor), so they
    // return the VALUE and THROW on failure; whoever holds a context answers the error. Same shape as number ops.
    // They speak plang types; CLR appears only at the NSec call (the 3rd-party perimeter).
    public global::app.type.item.binary.@this Sign(global::app.type.item.binary.@this bytes, global::app.type.item.text.@this secret)
    {
        var algorithm = SignatureAlgorithm.Ed25519;
        var privateKeyBytes = Convert.FromBase64String(secret.ToString());
        using var key = Key.Import(algorithm, privateKeyBytes, KeyBlobFormat.RawPrivateKey,
            new KeyCreationParameters { ExportPolicy = KeyExportPolicies.AllowPlaintextExport });
        return new global::app.type.item.binary.@this(algorithm.Sign(key, bytes.Value), bytes.Type);
    }

    public bool Verify(global::app.type.item.binary.@this bytes, global::app.type.item.binary.@this signature,
        global::app.type.item.text.@this identity)
    {
        var algorithm = SignatureAlgorithm.Ed25519;
        // the signer's key as it signed it, in an identity's one form (URL-safe, unpadded, from its birth): a key that
        // isn't that form exactly — the form its bytes write back to — is no signer's, and the signature doesn't verify
        var key = identity.ToString();
        if (signature.Value.Length == 0 || !System.Buffers.Text.Base64Url.IsValid(key)) return false;
        var publicKeyBytes = System.Buffers.Text.Base64Url.DecodeFromChars(key);
        if (System.Buffers.Text.Base64Url.EncodeToString(publicKeyBytes) != key) return false;
        // NSec refuses a key that isn't one of its algorithm's by throwing; to the math that is no signature
        try
        {
            var nsecPublicKey = NSec.Cryptography.PublicKey.Import(algorithm, publicKeyBytes, KeyBlobFormat.RawPublicKey);
            return algorithm.Verify(nsecPublicKey, bytes.Value, signature.Value);
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or CryptographicException or InvalidOperationException)
        {
            return false;
        }
    }
}
