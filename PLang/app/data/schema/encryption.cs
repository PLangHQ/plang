namespace app.data.schema;

using System.Buffers.Text;
using Data = global::app.data.@this;
using Encryption = global::app.module.crypto.type.encryption.@this;
using Identity = global::app.module.identity.Identity;
using Secret = global::app.module.crypto.type.encryption.Secret;
using XWing = global::app.module.crypto.type.encryption.XWing;

/// <summary>
/// The <c>@schema:encryption</c> reader: a closed value, and what its opener needs. It opens nothing: the read is sync, so
/// the async door that started it (plang's Decode) says whether the value opens. Read strictly, since what is bound into the
/// closed bytes is these fields and no others: a field it doesn't know, one missing, given twice or written another way,
/// and a form or a part there is none of, is one and the same error, whatever is wrong.
/// </summary>
internal sealed class encryption : ISchemaReader
{
    public string Schema => Encryption.Schema;

    public Data Read(ref global::app.type.item.kind.json.Reader reader)
    {
        long version = 0;
        var field = new System.Collections.Generic.Dictionary<string, string>(System.StringComparer.Ordinal);

        reader.BeginObject();
        while (reader.NextName(out var name))
        {
            if (name == "v")
            {
                if (version != 0 || reader.Peek() != global::app.type.format.TokenKind.Number
                    || !long.TryParse(reader.RawValue(), System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture, out version)
                    || version != Encryption.Version) throw Malformed();
                continue;
            }
            if (reader.Peek() != global::app.type.format.TokenKind.String || !field.TryAdd(name, reader.String())) throw Malformed();
        }
        reader.EndObject();

        field.Remove(Data.WireSchema);
        if (version == 0 || !field.Remove("type", out var algorithm) || !IsAlgorithm(algorithm)
            || !field.Remove("part", out var part)
            || !field.Remove("nonce", out var nonce) || !IsBase64Url(nonce)
            || !field.Remove("value", out var closed) || !IsBase64Url(closed)) throw Malformed();

        var context = reader.Context;
        var type = context.App.type.list[typeof(Encryption)];
        // an algorithm this app doesn't have is no kind of its, and nothing of it is kept in the app: it says nothing of
        // its nonce, so the value reads, and stays closed
        if (type.kind[algorithm] is global::app.module.crypto.type.encryption.kind.@this known)
        {
            if (Base64Url.GetMaxDecodedLength(nonce.Length) != known.Nonce) throw Malformed();
            type = type.Kinded(known.Name);
        }

        // what is left are its part's own fields: those, each as long as it is written, and no others
        Encryption value;
        if (part == Secret.Word && field.Count == 2
            && field.TryGetValue("key", out var key) && Is(key, global::app.module.crypto.type.encryption.key.@this.IdLength)
            && field.TryGetValue("salt", out var salt) && Is(salt, Secret.SaltLength))
            value = new Secret(type, algorithm, key, salt, nonce, closed);
        else if (part == XWing.Word && field.Count == 3
            && field.TryGetValue("identity", out var identity) && identity.Length <= XWing.IdentityLength && IsBase64Url(identity)
            && field.TryGetValue("ciphertext", out var ciphertext)
            && Is(ciphertext, global::app.module.crypto.type.encryption.key.pair.@this.CiphertextLength)
            && field.TryGetValue("check", out var check) && Is(check, XWing.CheckLength))
            value = new XWing(type, algorithm, new Identity(context.App.type.list[typeof(Identity)]) { PublicKey = identity },
                ciphertext, check, nonce, closed);
        else throw Malformed();
        return new Data("", value, context: context) { Encryption = value };
    }

    // Whether it is base64url of this many bytes
    private bool Is(string text, int length) => IsBase64Url(text) && Base64Url.GetMaxDecodedLength(text.Length) == length;

    // Whether it is written as an algorithm's name is, known here or not
    private bool IsAlgorithm(string? text)
        => text is { Length: > 0 and <= 32 } && text.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-');

    // Whether it is written as base64url writes it, told without decoding it: its own characters alone, and in the last
    // group none that stands for bits no byte has
    private bool IsBase64Url(string? text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        foreach (var c in text)
            if (!char.IsAsciiLetterOrDigit(c) && c is not ('-' or '_')) return false;
        return (text.Length % 4) switch
        {
            0 => true,
            // two characters are one byte and four bits more, three are two bytes and two bits more: those are zero
            2 => text[^1] is 'A' or 'Q' or 'g' or 'w',
            3 => "AEIMQUYcgkosw048".Contains(text[^1]),
            _ => false,
        };
    }

    private global::app.error.DeclinedException Malformed() => new(new global::app.error.@this(
        "This is no encrypted value plang can read: its layer is malformed.", "EncryptionInvalid", 400));
}
