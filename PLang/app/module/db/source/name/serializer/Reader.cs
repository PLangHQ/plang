namespace app.module.db.source.name.serializer;

/// <summary>Reads the name of a data source: its text is the name, read where it stands, with nothing in it opened.</summary>
public sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    /// <summary>A name is read where it stands, never kept as content to parse later.</summary>
    public bool IsEager => true;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        var type = reader.Context.App.type.list;
        if (reader.Null()) return new global::app.type.item.@null.@this(type[typeof(name.@this)]);
        return reader.Peek() == global::app.type.format.TokenKind.String ? new name.@this(reader.String(), type)
            : throw new global::app.error.DeclinedException(new Error("The name of a data source is a text: users/%user.id%.", "DataSourceNameRefused", 400));
    }
}
