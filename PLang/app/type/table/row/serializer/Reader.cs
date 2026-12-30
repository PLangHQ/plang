namespace app.type.table.row.serializer;

/// <summary>
/// Reads a <see cref="app.type.table.row.@this"/> as plang's own format writes it: an object, whose names are its columns.
/// What is in a column isn't written, so it may be any. A value is kept as it came, read when it is asked for.
/// </summary>
internal sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        var type = reader.Context.App.type.list["row"];
        if (reader.Null()) return new global::app.type.item.@null.@this(type);
        if (reader.Peek() != global::app.type.format.TokenKind.Object)
            throw new global::app.error.DeclinedException(new global::app.error.@this("a row is read from its columns' names and values", "CreateItemDeclined", 400));
        var column = new column.list.@this([], type);
        var cell = Cells(ref reader, ref column);
        return column.Row(cell);
    }

    /// <summary>The values of the object the reader is at, each where its column stands; a name that is no
    /// <paramref name="column"/> is one more.</summary>
    internal object?[] Cells<TReader>(ref TReader reader, ref column.list.@this column)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        var context = reader.Context;
        var cell = new object?[column.Count];
        reader.BeginObject();
        while (reader.NextName(out var name))
        {
            if (column.At(name) is not { } at)
            {
                at = column.Count;
                column = column.Add(new global::app.type.property.@this { Name = name, Type = context.App.type.list["item"] });
                System.Array.Resize(ref cell, column.Count);
            }
            cell[at] = context.Json.Entry(ref reader);
        }
        reader.EndObject();
        return cell;
    }
}
