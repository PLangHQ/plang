namespace app.type.item.serializer;

/// <summary>
/// Typed (<see cref="app.type.reader.ITypeReader"/>) pull reader for the <c>item</c>
/// shape — a json payload of unknown shape (the universal value). Same streaming
/// decode as the <c>object</c> reader (born-native names an unknown-shape json
/// payload <c>item</c>); the value pulls off the single pass via the shared
/// <see cref="json"/> parser, no DOM.
/// </summary>
public sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        var context = reader.Context;
        if (reader.Null()) return new global::app.type.item.@null.@this(context.App.type.list[new global::app.type.@this("item", kind), context]);
        var parser = new json(context);
        return global::app.type.item.@this.Create(parser.Read(ref reader), context);
    }
}
