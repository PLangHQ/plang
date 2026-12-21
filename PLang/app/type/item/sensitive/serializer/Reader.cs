namespace app.type.item.sensitive.serializer;

/// <summary>
/// Typed (<see cref="app.type.reader.ITypeReader"/>) pull reader for <see cref="app.type.item.sensitive.@this"/> — what
/// plang's store kept whole reads back as the sensitive value.
/// </summary>
public sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
        => reader.Null() ? new global::app.type.item.@null.@this(reader.Context.App.type.list[new global::app.type.@this("sensitive", kind), reader.Context]) : new global::app.type.item.sensitive.@this(reader.String(), reader.Context.App.type.list[typeof(global::app.type.item.sensitive.@this)]);
}
