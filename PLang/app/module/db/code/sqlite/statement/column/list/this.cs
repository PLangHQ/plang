using SQLitePCL;

namespace app.module.db.code.sqlite.statement.column.list;

/// <summary>The columns of what a statement answers, or of a table a statement writes, in order, and the rows read by
/// them.</summary>
internal sealed class @this
{
    private readonly column.@this[] _column;
    // where each stands in what it is read from
    private readonly int[] _at;

    /// <summary>The columns <paramref name="statement"/> has now. Two of one name can't both be in a row, so they stop it.</summary>
    internal @this(sqlite3_stmt statement, global::app.type.list.@this type)
    {
        _column = new column.@this[raw.sqlite3_column_count(statement)];
        _at = new int[_column.Length];
        for (var i = 0; i < _column.Length; i++)
        {
            _column[i] = sqlite.statement.column.@this.Create(raw.sqlite3_column_name(statement, i).utf8_to_string(), raw.sqlite3_column_decltype(statement, i).utf8_to_string());
            _at[i] = i;
        }
        Property = new(_column.Select(column => new global::app.type.property.@this { Name = column.Name, Type = type[column.Type] }), type["row"]);
        if (Property.Count == _column.Length) return;
        var twice = _column.GroupBy(column => column.Name, StringComparer.OrdinalIgnoreCase).First(same => same.Count() > 1).Last().Name;
        throw new global::app.error.AppException(new Error(
            $"The SQL answers two columns named '{twice}', and a row holds one of each name. Name one of them with 'as': {twice} as other.", "ColumnTwice", 400));
    }

    /// <summary>The columns of <paramref name="table"/> whose values it keeps. One it works out at each read is none of them, and
    /// who reads it from a row is told so.</summary>
    internal @this(global::app.module.db.schema.table.@this table, global::app.type.list.@this type)
    {
        _at = [.. Enumerable.Range(0, table.Column.Count).Where(at => table.Column[at].IsStored)];
        _column = [.. _at.Select(at => sqlite.statement.column.@this.Create(table.Column[at].Name, table.Column[at].Type))];
        Property = new(_column.Select(column => new global::app.type.property.@this { Name = column.Name, Type = type[column.Type] }), type["row"],
            table.Column.Where(column => !column.IsStored).ToDictionary(column => column.Name, column => new Error(
                $"The rows of an event have no {column.Name}: {table.Name} works it out each time it is read, so the database doesn't say what it is as a row is "
                + "written. Write stored after it in Setup, and the database keeps it.", "ColumnNotStored", 400), StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>The columns as a table has them: each its name and its type.</summary>
    internal global::app.type.table.column.list.@this Property { get; }

    internal int Count => _column.Length;

    /// <summary>The row <paramref name="cell"/> reads, as a table keeps it: its values, where the columns stand.</summary>
    internal object?[] Row(cell.@this cell)
    {
        var row = new object?[_column.Length];
        for (var i = 0; i < row.Length; i++)
        {
            cell.Move(_at[i]);
            row[i] = _column[i].Read(cell);
        }
        return row;
    }

    /// <summary>About how many bytes <paramref name="row"/> takes, each of its values an object.</summary>
    internal long Bytes(object?[] row)
    {
        const int Each = 24;
        long size = Each;
        foreach (var value in row) size += 8 + value switch { null => 0, string text => Each + 2L * text.Length, byte[] bytes => Each + bytes.LongLength, _ => Each };
        return size;
    }
}
