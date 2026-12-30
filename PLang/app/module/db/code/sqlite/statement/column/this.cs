using SQLitePCL;

namespace app.module.db.code.sqlite.statement.column;

/// <summary>
/// A column of what a statement answers. A value comes back as the database holds it: a whole number, a number with a
/// fraction, a text, bytes, or empty. A column declared to hold what SQLite has no form for (<see cref="@bool"/>,
/// <see cref="datetime"/>, <see cref="date"/>, <see cref="time"/>) is a kind of its own, which makes the value that is meant.
/// </summary>
internal class @this(string name, string type)
{
    /// <summary>The name a row holds the value by.</summary>
    internal string Name { get; } = name;

    /// <summary>The plang type of what is in it, as it is declared; <c>item</c> where nothing says.</summary>
    internal string Type { get; } = type;

    /// <summary>The value in this column, at <paramref name="at"/>, of the row <paramref name="statement"/> stands on.</summary>
    internal virtual object? Read(sqlite3_stmt statement, int at) => raw.sqlite3_column_type(statement, at) switch
    {
        raw.SQLITE_INTEGER => raw.sqlite3_column_int64(statement, at),
        raw.SQLITE_FLOAT => raw.sqlite3_column_double(statement, at),
        raw.SQLITE_TEXT => System.Text.Encoding.UTF8.GetString(Text(statement, at)),
        raw.SQLITE_BLOB => raw.sqlite3_column_blob(statement, at).ToArray(),
        _ => null,
    };

    /// <summary>The text there, in UTF-8, by its length, so one with a zero in it is whole. A file may keep its text in
    /// UTF-16: asked for as text, SQLite makes it UTF-8, and only then are its bytes that.</summary>
    private protected ReadOnlySpan<byte> Text(sqlite3_stmt statement, int at)
    {
        raw.sqlite3_column_text(statement, at);
        return raw.sqlite3_column_blob(statement, at);
    }

    /// <summary>The column <paramref name="name"/>, of the kind that reads what it is <paramref name="declared"/> to hold:
    /// by what the words hold, in SQLite's order, after the ones SQLite has no form for. One that is worked out (count(*))
    /// declares nothing.</summary>
    internal static @this Create(string name, string? declared)
    {
        if (string.IsNullOrEmpty(declared)) return new(name, "item");
        if (Is("BOOL")) return new @bool(name);
        if (Is("DATETIME") || Is("TIMESTAMP")) return new datetime(name);
        if (Is("DATE")) return new date(name);
        if (Is("TIME")) return new time(name);
        return new(name, Has("INT") ? "number"
            : Has("CHAR") || Has("CLOB") || Has("TEXT") ? "text"
            : Has("BLOB") ? "binary"
            : Has("REAL") || Has("FLOA") || Has("DOUB") || Has("NUM") || Has("DEC") ? "number"
            : "item");

        bool Is(string word) => declared.StartsWith(word, StringComparison.OrdinalIgnoreCase);
        bool Has(string word) => declared.Contains(word, StringComparison.OrdinalIgnoreCase);
    }
}
