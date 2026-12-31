using SQLitePCL;

namespace app.module.db.code.sqlite.statement.column;

/// <summary>A column declared to hold a yes or a no, which SQLite keeps as 1 and 0. Any other value in it comes as it is.</summary>
internal sealed class @bool(string name) : @this(name, "bool")
{
    // the two there are, made once for the column
    private readonly object _yes = true, _no = false;

    internal override object? Read(cell.@this cell)
    {
        if (cell.Code != raw.SQLITE_INTEGER) return base.Read(cell);
        return cell.Whole switch { 0 => _no, 1 => _yes, var number => number };
    }
}
