namespace app.data.schema;

using Argon2id = global::app.module.crypto.type.encryption.Argon2id;
using Data = global::app.data.@this;
using Encryption = global::app.module.crypto.type.encryption.@this;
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
        // each a text or a whole number: no other is written in the layer
        var field = new System.Collections.Generic.Dictionary<string, object>(System.StringComparer.Ordinal);

        reader.BeginObject();
        while (reader.NextName(out var name))
        {
            object read;
            if (reader.Peek() == global::app.type.format.TokenKind.String) read = reader.String();
            else if (reader.Peek() == global::app.type.format.TokenKind.Number
                && long.TryParse(reader.RawValue(), System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture, out var number)) read = number;
            else throw Malformed();
            if (!field.TryAdd(name, read)) throw Malformed();
        }
        reader.EndObject();

        field.Remove(Data.WireSchema);
        if (!field.Remove("v", out var version) || version is not Encryption.Version
            || !field.Remove("type", out var word) || word is not string algorithm || !IsAlgorithm(algorithm)) throw Malformed();

        var context = reader.Context;
        var type = context.App.type.list[typeof(Encryption)];
        // an algorithm this app doesn't have is no kind of its, and nothing of it is kept in the app: the value reads, and
        // stays closed
        if (type.kind[algorithm] is global::app.module.crypto.type.encryption.kind.@this known) type = type.Kinded(known.Name);

        // each part knows its own fields: those are its set and no others
        var value = Secret.Read(type, algorithm, field) ?? (Encryption?)XWing.Read(type, algorithm, field)
            ?? Argon2id.Read(type, algorithm, field) ?? throw Malformed();
        return new Data("", value, context: context) { Encryption = value };
    }

    // Whether it is written as an algorithm's name is, known here or not
    private bool IsAlgorithm(string text)
        => text is { Length: > 0 and <= 32 } && text.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-');

    private global::app.error.DeclinedException Malformed() => new(new global::app.error.@this(
        "This is no encrypted value plang can read: its layer is malformed.", "EncryptionInvalid", 400));
}
