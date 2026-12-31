namespace app.module.crypto.type.encryption.serializer;

/// <summary>
/// Reads an encrypted value that is a value itself (in a dict, a list, a property): written as the layer it is, so the
/// layer's own reader reads it. It never opens by itself.
/// </summary>
internal sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        var context = reader.Context;
        if (reader.Null()) return new global::app.type.item.@null.@this(context.App.type.list[typeof(@this)].Kinded(kind));
        if (reader.Peek() != global::app.type.format.TokenKind.Object)
            throw new global::app.error.DeclinedException(new global::app.error.@this(
                "an encrypted value is read from the layer it was written as", "CreateItemDeclined", 400));

        var raw = reader.RawValue();
        var utf8 = new System.Text.Json.Utf8JsonReader(raw);
        utf8.Read();
        var json = new global::app.type.item.kind.json.Reader(utf8, raw, reader.View, context, reader.Source);
        return global::app.data.schema.@this.Instance.Reader(@this.Schema).Read(ref json).Peek();
    }
}
