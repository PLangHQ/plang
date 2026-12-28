namespace app.type.item.setting.serializer;

/// <summary>
/// Reads a <see cref="app.type.item.setting.@this"/> as its base type: a node that holds no record, so an object of no
/// kind reads as not there. Anything else (an older-shape row, whose kind is its path; a value that is no object) is read
/// as a record, and the setting's own <c>Create</c> says why it can't be made. A class of options has a type of its own,
/// which this never reads.
/// </summary>
internal sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        var type = reader.Context.App.type.list[typeof(global::app.type.item.setting.@this)];
        if (!string.IsNullOrEmpty(kind) || reader.Peek() != global::app.type.format.TokenKind.Object)
            return new global::app.type.reader.Record(type.Name).Read(ref reader, kind);
        reader.Skip();
        return new global::app.type.item.@null.@this(type);
    }
}
