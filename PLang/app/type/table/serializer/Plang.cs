namespace app.type.table.serializer;

/// <summary>
/// Reads a <see cref="app.type.table.@this"/> as plang's own format writes it: its headers, and its rows, each keyed by
/// header. A cell is kept as it came, read when it is asked for. The characters of a format (csv) are read by that
/// format's reader (<see cref="Reader"/>).
/// </summary>
internal sealed class Plang : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        var context = reader.Context;
        var type = context.App.type.list["table"];
        if (reader.Null()) return new global::app.type.item.@null.@this(type);
        if (reader.Peek() != global::app.type.format.TokenKind.Object)
            throw new global::app.error.DeclinedException(new global::app.error.@this(
                "a table is read from its headers and its rows", "CreateItemDeclined", 400));

        var column = new global::app.type.property.list.@this();
        var rows = System.Collections.Immutable.ImmutableList.CreateBuilder<object?>();
        var dict = new global::app.type.item.dict.serializer.Reader();
        reader.BeginObject();
        while (reader.NextName(out var name))
        {
            switch (name)
            {
                case "headers":
                    reader.BeginArray();
                    // the names are all that is written of a column, so what is in one may be any
                    while (reader.NextElement())
                        column.Add(new global::app.type.property.@this { Name = reader.String(), Type = context.App.type.list["item"] });
                    reader.EndArray();
                    break;
                case "rows":
                    reader.BeginArray();
                    while (reader.NextElement())
                    {
                        var row = new Dictionary<string, object?>(System.StringComparer.OrdinalIgnoreCase);
                        if (dict.Read(ref reader, null) is global::app.type.item.dict.@this cells)
                            foreach (var cell in cells.Entries(context)) row[cell.Name] = cell;
                        rows.Add(row);
                    }
                    reader.EndArray();
                    break;
                default:
                    reader.Skip();
                    break;
            }
        }
        reader.EndObject();
        return new global::app.type.table.@this(column, rows.ToImmutable(), type);
    }
}
