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
        // the text's own bytes, by its length: one with a zero in it is whole
        raw.SQLITE_TEXT => System.Text.Encoding.UTF8.GetString(raw.sqlite3_column_blob(statement, at)),
        raw.SQLITE_BLOB => raw.sqlite3_column_blob(statement, at).ToArray(),
        _ => null,
    };
}
