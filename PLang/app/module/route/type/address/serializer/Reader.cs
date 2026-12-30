namespace app.module.route.type.address.serializer;

/// <summary>
/// Typed (<see cref="app.type.reader.ITypeReader"/>) pull reader for <c>route.address</c>: the text is the address, a
/// <c>%name%</c> in it kept as it is written.
/// </summary>
public sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    /// <summary>A name is read where it stands — never captured as content to parse later.</summary>
    public bool IsEager => true;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        var type = reader.Context.App.type.list[typeof(@this)];
        if (reader.Null()) return new global::app.type.item.@null.@this(type);
        return new @this(reader.Peek() == global::app.type.format.TokenKind.Number ? reader.Number().ToString() ?? "" : reader.String(), type);
    }
}
