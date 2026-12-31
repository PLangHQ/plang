using raw = SQLitePCL.raw;

namespace app.module.db.code.sqlite.allow;

/// <summary>
/// What <c>db.alter</c> may do: change a table in the program's own database. SQLite does it by changing the SQL in its own
/// list, the temporary tables' too, with functions of its own, and looks through the rows when a new column has a check.
/// It names the table it changes, and not the name one is given, so the table of what Setup has run is looked at as well.
/// </summary>
public sealed record alter : @this
{
    public override string Name => "alter";

    protected override bool Names(act.@this act, act.@this? first) => act.Code switch
    {
        // here the database is the first name
        raw.SQLITE_ALTER_TABLE => act.First == "main",
        _ when !Takes(first) => false,
        raw.SQLITE_UPDATE => act.IsReserved,
        raw.SQLITE_SELECT => true,
        raw.SQLITE_READ => act.IsMain || act.IsReserved,
        raw.SQLITE_PRAGMA => act.First == "quick_check",
        _ => act.IsPlain,
    };

    internal override bool Takes(act.@this? first) => first is { Code: raw.SQLITE_ALTER_TABLE };
}
