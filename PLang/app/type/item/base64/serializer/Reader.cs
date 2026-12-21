namespace app.type.item.base64.serializer;

public sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        var type = reader.Context.App.type.list["base64"].Kinded(kind);
        if (reader.Null()) return new global::app.type.item.@null.@this(type);
        // Validation home: a slot DECLARED base64 must hold one. Parse's FormatException
        // rides source.Value's catch → MaterializeFailed, named to the binding. A data-url's own mime is its kind.
        return @this.Parse(reader.String(), type, reader.Context);
    }
}
