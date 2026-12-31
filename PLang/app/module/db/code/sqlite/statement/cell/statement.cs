using SQLitePCL;

namespace app.module.db.code.sqlite.statement.cell;

/// <summary>A value in the row <paramref name="handle"/>, a statement, stands on.</summary>
internal sealed class statement(sqlite3_stmt handle) : @this
{
    private int _at;

    internal override void Move(int at) => _at = at;

    internal override int Code => raw.sqlite3_column_type(handle, _at);

    internal override long Whole => raw.sqlite3_column_int64(handle, _at);

    internal override double Fraction => raw.sqlite3_column_double(handle, _at);

    internal override string Text => raw.sqlite3_column_text(handle, _at).utf8_to_string();

    internal override ReadOnlySpan<byte> Letters
    {
        get
        {
            // a file may keep its text in UTF-16: asked for as text, SQLite makes it UTF-8, and only then are its bytes that
            raw.sqlite3_column_text(handle, _at);
            return Bytes;
        }
    }

    internal override ReadOnlySpan<byte> Bytes => raw.sqlite3_column_blob(handle, _at);
}
