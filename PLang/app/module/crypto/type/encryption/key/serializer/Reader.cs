namespace app.module.crypto.type.encryption.key.serializer;

/// <summary>
/// Typed (<see cref="app.type.reader.ITypeReader"/>) pull reader for an encryption key: a record as the read's view shows
/// it, so the app's own store gives a key whole and what arrives gives its public half alone, whatever else is in it. A
/// text names one of the app's keys in a view that shows a key's name, and is refused in any other; any other token is the
/// key's own birth's.
/// </summary>
public sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    /// <summary>A record is read where it stands, so a signature over it is checked against what was taken from it: one
    /// that covers a name, or an id, doesn't hold.</summary>
    public bool IsEager => true;

    public bool Reads(global::app.type.format.TokenKind token) => token == global::app.type.format.TokenKind.Object;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        if (reader.Peek() != global::app.type.format.TokenKind.Object)
        {
            var item = new global::app.type.reader.Record("encryption.key").Read(ref reader, kind);
            if (item is not key.@this named || named.IsNamed(reader.View)) return item;
            throw new global::app.error.DeclinedException(new global::app.error.@this(
                "A text that arrived is no encryption key: a name is one of the app's own keys, and only the app itself names one.",
                "CreateItemDeclined", 400));
        }
        var record = (global::app.type.item.dict.@this)new global::app.type.item.dict.serializer.Reader().Read(ref reader, null);
        var read = key.@this.Read(record, reader.Context, reader.View);
        if (read.Wrong is { } wrong) throw new global::app.error.DeclinedException(wrong);
        return read;
    }
}
