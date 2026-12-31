namespace app.type.item.signature;

using bound = global::app.module.crypto.type.bound.@this;

/// <summary>
/// What a signature's key signs: its signer's words, as their characters were sent. Read from a layer
/// (<c>data/schema/signature.cs</c>), written in one (<see cref="@this.Fields"/>), and never made anew from what they mean, so
/// one another language wrote holds here, and holds for whoever it is sent on to.
/// </summary>
public sealed partial class @this
{
    /// <summary>Those of the signer's words held here as what they mean (a date, a digest), as their characters were sent:
    /// when it was made, its end (empty: none named), and its hash's kind and digest.</summary>
    internal sealed record Word(string Created, string Expires, string Kind, string Hash);

    private readonly Word _word;

    /// <summary>What the key signs: each of the signer's words after its length, in this order. No part of what travels is
    /// left out: the value is there by its hash, and the signer by the public key.</summary>
    internal byte[] ToSigningBytes()
        => new bound("plang signature 1", [.. new[]
        {
            Algorithm.ToString(), Nonce.ToString(), _word.Created, _word.Expires, Identity.PublicKey, _word.Kind, _word.Hash,
        }.Concat(Contract?.Text ?? []).Select(System.Text.Encoding.UTF8.GetBytes)]).Bytes;

    internal static byte[] SafeBase64(string? s)
    {
        if (string.IsNullOrEmpty(s)) return System.Array.Empty<byte>();
        // a hash or signature that isn't base64 is a malformed signature — not one that merely doesn't verify
        try { return System.Convert.FromBase64String(s); }
        catch (System.FormatException ex)
        {
            throw new global::app.error.AppException($"a signature field isn't base64: {ex.Message}", ex, "SignatureMalformed", 400);
        }
    }
}
