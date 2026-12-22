namespace app.type.table.serializer;

/// <summary>
/// Typed (<see cref="app.type.reader.ITypeReader"/>) pull reader for the <c>table</c>
/// shape encoded as <c>csv</c> — the kind names the encoding, so the wire value is
/// the csv text token. Pulls the string and parses it to a grid through the
/// RFC-4180 decode <see cref="csv.Read"/> (header row + keyed rows). Registered at <c>(table, csv)</c>.
/// </summary>
public sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => "csv";

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        var context = reader.Context;
        if (reader.Null()) return new global::app.type.item.@null.@this(context.App.type.list[new global::app.type.@this("table", kind), context]);
        return (global::app.type.item.@this)(csv.Read(reader.String(), kind ?? "csv", context)
            ?? new global::app.type.item.@null.@this(context.App.type.list[new global::app.type.@this("table", kind), context]));
    }
}
