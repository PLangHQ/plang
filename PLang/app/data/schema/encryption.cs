namespace app.data.schema;

using System.Buffers.Text;
using Data = global::app.data.@this;
using Encryption = global::app.module.crypto.type.encryption.@this;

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
        string? algorithm = null, part = null, id = null, salt = null, nonce = null, closed = null;
        var read = new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal);

        reader.BeginObject();
        while (reader.NextName(out var name))
        {
            if (!read.Add(name)) throw Malformed();
            if (name == "v")
            {
                if (reader.Peek() != global::app.type.format.TokenKind.Number
                    || !long.TryParse(reader.RawValue(), System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture, out version)) throw Malformed();
                continue;
            }
            if (reader.Peek() != global::app.type.format.TokenKind.String) throw Malformed();
            var text = reader.String();
            switch (name)
            {
                case Data.WireSchema: break;
                case "type": algorithm = text; break;
                case "part": part = text; break;
                case "key": id = text; break;
                case "salt": salt = text; break;
                case "nonce": nonce = text; break;
                case "value": closed = text; break;
                default: throw Malformed();
            }
        }
        reader.EndObject();

        if (version != Encryption.Version || part != Encryption.Own || string.IsNullOrEmpty(algorithm) || string.IsNullOrEmpty(id)
            || !IsBase64Url(salt) || Base64Url.GetMaxDecodedLength(salt!.Length) != Encryption.SaltLength
            || !IsBase64Url(nonce) || !IsBase64Url(closed)) throw Malformed();

        var context = reader.Context;
        var type = context.App.type.list[typeof(Encryption)].Kinded(algorithm);
        // an algorithm this app doesn't have says nothing of its nonce: the value reads, and stays closed
        if (type.kind is global::app.module.crypto.type.encryption.kind.@this known
            && Base64Url.GetMaxDecodedLength(nonce!.Length) != known.Nonce) throw Malformed();
        var value = new Encryption(type, part, id, salt!, nonce!, closed!, arrived: true);
        return new Data("", value, context: context) { Encryption = value };
    }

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
