using SQLitePCL;

namespace app.module.db.code.sqlite.statement.column;

/// <summary>A column declared to hold a moment, a day or a time of day, which SQLite keeps as a text. A text that isn't
/// one, and any other value in it, comes as it is.</summary>
internal abstract class written(string name, string type) : @this(name, type)
{
    // the longest any of them is written: 2026-12-29T10:00:00.1234567+00:00
    private const int Longest = 40;

    /// <summary>What <paramref name="text"/> says; null when it says none.</summary>
    private protected abstract object? Parse(ReadOnlySpan<char> text);

    internal override object? Read(sqlite3_stmt statement, int at)
    {
        if (raw.sqlite3_column_type(statement, at) != raw.SQLITE_TEXT) return base.Read(statement, at);
        // a file may keep its text in UTF-16: asked for as text, SQLite makes it UTF-8, and only then are its bytes that
        raw.sqlite3_column_text(statement, at);
        var bytes = raw.sqlite3_column_blob(statement, at);
        if (bytes.Length <= Longest)
        {
            Span<char> text = stackalloc char[Longest];
            if (Parse(text[..System.Text.Encoding.UTF8.GetChars(bytes, text)]) is { } value) return value;
        }
        return base.Read(statement, at);
    }
}
