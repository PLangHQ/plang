namespace app.module.webserver.type.webserver.serializer;

/// <summary>
/// Typed (<see cref="app.type.reader.ITypeReader"/>) pull reader for <c>webserver</c>: a server is written by its host,
/// read as that text and selected when its slot reads it, as a goal is by its name.
/// </summary>
public sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        var list = reader.Context.App.type.list;
        if (reader.Null()) return new global::app.type.item.@null.@this(list[typeof(@this)]);
        return new global::app.type.item.text.@this(
            reader.Peek() == global::app.type.format.TokenKind.Number ? reader.Number().ToString() ?? "" : reader.String(),
            list[typeof(global::app.type.item.text.@this)]);
    }
}
