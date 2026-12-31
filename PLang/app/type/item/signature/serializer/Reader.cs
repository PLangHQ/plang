namespace app.type.item.signature.serializer;

/// <summary>
/// Reads a <see cref="app.type.item.signature.@this"/> that is a value itself (<c>%signed!signature%</c>, kept): written as
/// the layer it is, so the layer's own reader reads it, and the value is the layer, not the Data it is over. It is as it
/// arrived, checked by nobody, so the Data it is over holds no signature: it is no proof of it.
/// </summary>
internal sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        var context = reader.Context;
        if (reader.Null()) return new global::app.type.item.@null.@this(context.App.type.list["signature"].Kinded(kind));
        if (reader.Peek() != global::app.type.format.TokenKind.Object)
            throw new global::app.error.DeclinedException(new global::app.error.@this(
                "a signature is read from the layer it was written as", "CreateItemDeclined", 400));

        var raw = reader.RawValue();
        var utf8 = new System.Text.Json.Utf8JsonReader(raw);
        utf8.Read();
        // it arrived before it was kept, sent by nobody here: the record right under it may hold a signed layer, as a file's
        var json = new global::app.type.item.kind.json.Reader(utf8, raw, reader.View, context, reader.Source)
            { Arrival = new global::app.type.item.signature.@this.Arrival(global::app.View.Out) };
        var data = global::app.data.schema.@this.Instance.Reader(global::app.type.item.signature.@this.WireSchemaSignature)
            .Read(ref json);
        // the one that was kept is the outermost: it holds those it is over
        var signature = data.Signature!.Sender!;
        // a Data that holds a signature was checked by the read that brought it, and this one was not: it holds none
        data.Signature = null;
        return signature;
    }
}
