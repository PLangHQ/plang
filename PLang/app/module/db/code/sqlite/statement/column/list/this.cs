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
            var column = One(raw.sqlite3_column_name(statement, i).utf8_to_string(), raw.sqlite3_column_decltype(statement, i).utf8_to_string());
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

    /// <summary>The row <paramref name="statement"/> stands on.</summary>
    internal global::app.type.item.dict.@this Row(sqlite3_stmt statement)
    {
        for (var i = 0; i < _column.Length; i++) _row[i] = _column[i].Read(statement, i);
        return _row.Make();
    }

    // The column of the type it is declared, read as SQLite reads one: by what the words hold, in SQLite's order, after
    // the ones SQLite has no form for. One that is worked out (count(*)) declares nothing.
    private static column.@this One(string name, string? declared)
    {
        if (string.IsNullOrEmpty(declared)) return new(name, "item");
        if (Is("BOOL")) return new column.@bool(name);
        if (Is("DATETIME") || Is("TIMESTAMP")) return new column.datetime(name);
        if (Is("DATE")) return new column.date(name);
        if (Is("TIME")) return new column.time(name);
        return new(name, Has("INT") ? "number"
            : Has("CHAR") || Has("CLOB") || Has("TEXT") ? "text"
            : Has("BLOB") ? "binary"
            : Has("REAL") || Has("FLOA") || Has("DOUB") || Has("NUM") || Has("DEC") ? "number"
            : "item");

        bool Is(string word) => declared.StartsWith(word, StringComparison.OrdinalIgnoreCase);
        bool Has(string word) => declared.Contains(word, StringComparison.OrdinalIgnoreCase);
    }
}
