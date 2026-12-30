using raw = SQLitePCL.raw;

namespace app.module.db.code.sqlite.allow;

/// <summary>What <c>db.insert</c> may do: add rows to a table in the program's own database, and read what the row says of
/// other tables.</summary>
public sealed record insert : @this
{
    public override string Name => "insert";

    protected override bool Names(act.@this act) => act.Code switch
    {
        raw.SQLITE_INSERT => act.IsMain && !act.IsMaster,
        raw.SQLITE_SELECT or raw.SQLITE_RECURSIVE => true,
        raw.SQLITE_READ => act.IsMain,
        _ => act.IsPlain,
    };
}
