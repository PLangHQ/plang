using SQLitePCL;

namespace app.module.db.code.sqlite.statement.column.list;

/// <summary>The columns of what a statement answers, in order, and the rows made of them.</summary>
internal sealed class @this
{
    private readonly column.@this[] _column;
    // makes the rows, which all share the columns' names
    private readonly global::app.type.table.row.@this _row;

    /// <summary>The columns <paramref name="statement"/> has now. Two of one name can't both be in a row, so they stop it.</summary>
    internal @this(sqlite3_stmt statement, global::app.type.list.@this type)
    {
        _column = new column.@this[raw.sqlite3_column_count(statement)];
        for (var i = 0; i < _column.Length; i++)
        {
            var column = sqlite.statement.column.@this.Create(raw.sqlite3_column_name(statement, i).utf8_to_string(), raw.sqlite3_column_decltype(statement, i).utf8_to_string());
            if (Property[column.Name] != null)
                throw new global::app.error.AppException(new Error(
                    $"The SQL answers two columns named '{column.Name}', and a row holds one of each name. Name one of them with 'as': {column.Name} as other.", "ColumnTwice", 400));
            _column[i] = column;
            Property.Add(new global::app.type.property.@this { Name = column.Name, Type = type[column.Type] });
        }
        _row = new([.. _column.Select(column => column.Name)], type["dict"]);
    }

    /// <summary>The columns as a table has them: each its name and its type.</summary>
    internal global::app.type.property.list.@this Property { get; } = new();

    internal int Count => _column.Length;

    /// <summary>The row <paramref name="statement"/> stands on. The columns are kept as long as the statement, so nothing of
    /// the row stays here, whether it was read or something stopped it.</summary>
    internal global::app.type.item.dict.@this Row(sqlite3_stmt statement)
    {
        try
        {
            for (var i = 0; i < _column.Length; i++) _row[i] = _column[i].Read(statement, i);
            return _row.Make();
        }
        finally { _row.Clear(); }
    }
}
