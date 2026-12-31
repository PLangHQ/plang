using SQLitePCL;

namespace app.module.db.code.sqlite.statement.column;

/// <summary>
/// A column of what a statement answers, or of a table a statement writes. A value comes back as the database holds it: a
/// whole number, a number with a fraction, a text, bytes, or empty. A column declared to hold what SQLite has no form for
/// (<see cref="@bool"/>, <see cref="datetime"/>, <see cref="date"/>, <see cref="time"/>), or what it holds in another one now
/// and then (<see cref="real"/>), is a kind of its own, which makes the value that is meant.
/// </summary>
internal class @this(string name, string type)
{
    /// <summary>The name a row holds the value by.</summary>
    internal string Name { get; } = name;

    /// <summary>The plang type of what is in it, as it is declared; <c>item</c> where nothing says.</summary>
    internal string Type { get; } = type;

    /// <summary>The value in this column, which <paramref name="cell"/> is at.</summary>
    internal virtual object? Read(cell.@this cell) => cell.Code switch
    {
        raw.SQLITE_INTEGER => cell.Whole,
        raw.SQLITE_FLOAT => cell.Fraction,
        // by its length, so one with a zero in it is whole
        raw.SQLITE_TEXT => cell.Text,
        raw.SQLITE_BLOB => cell.Bytes.ToArray(),
        _ => null,
    };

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
        if (Has("INT")) return new(name, "number");
        if (Has("CHAR") || Has("CLOB") || Has("TEXT")) return new(name, "text");
        if (Has("BLOB")) return new(name, "binary");
        if (Has("REAL") || Has("FLOA") || Has("DOUB")) return new real(name);
        return new(name, Has("NUM") || Has("DEC") ? "number" : "item");

        bool Is(string word) => declared.StartsWith(word, StringComparison.OrdinalIgnoreCase);
        bool Has(string word) => declared.Contains(word, StringComparison.OrdinalIgnoreCase);
    }
}
