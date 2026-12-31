using SQLitePCL;

namespace app.module.db.code.sqlite.statement.column;

/// <summary>A column declared to hold a number with a fraction. SQLite keeps 5.0 there as the whole number it is, to save
/// room, and makes it 5.0 again when a statement reads it, but not when it tells of the row as it is written.</summary>
internal sealed class real(string name) : @this(name, "number")
{
    internal override object? Read(cell.@this cell) => cell.Code == raw.SQLITE_INTEGER ? cell.Fraction : base.Read(cell);
}
