using SQLitePCL;

namespace app.module.db.code.sqlite.statement.column.list;

/// <summary>The columns of what a statement answers, in order, and the rows read by them.</summary>
internal sealed class @this
{
    private readonly column.@this[] _column;

    /// <summary>The columns <paramref name="statement"/> has now. Two of one name can't both be in a row, so they stop it.</summary>
    internal @this(sqlite3_stmt statement, global::app.type.list.@this type)
    {
        _column = new column.@this[raw.sqlite3_column_count(statement)];
        for (var i = 0; i < _column.Length; i++)
            _column[i] = sqlite.statement.column.@this.Create(raw.sqlite3_column_name(statement, i).utf8_to_string(), raw.sqlite3_column_decltype(statement, i).utf8_to_string());
        Property = new(_column.Select(column => new global::app.type.property.@this { Name = column.Name, Type = type[column.Type] }), type["row"]);
        if (Property.Count == _column.Length) return;
        var twice = _column.GroupBy(column => column.Name, StringComparer.OrdinalIgnoreCase).First(same => same.Count() > 1).Last().Name;
        throw new global::app.error.AppException(new Error(
            $"The SQL answers two columns named '{twice}', and a row holds one of each name. Name one of them with 'as': {twice} as other.", "ColumnTwice", 400));
    }

    /// <summary>The columns as a table has them: each its name and its type.</summary>
    internal global::app.type.table.column.list.@this Property { get; }

    internal int Count => _column.Length;

    /// <summary>The row <paramref name="statement"/> stands on, as a table keeps it: its values, where the columns
    /// stand.</summary>
    internal object?[] Row(sqlite3_stmt statement)
    {
        var row = new object?[_column.Length];
        for (var i = 0; i < row.Length; i++) row[i] = _column[i].Read(statement, i);
        return row;
    }
}
