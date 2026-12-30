using raw = SQLitePCL.raw;

namespace app.module.db.code.sqlite.allow;

/// <summary>What <c>db.drop</c> may do: drop a table, an index or a view of the program's own database. SQLite takes it out of
/// its own list first, and then the rows; a statement that begins with the rows is a delete, and refused.</summary>
public sealed record drop : @this
{
    public override string Name => "drop";

    protected override bool Names(act.@this act, act.@this? first) => act.Code switch
    {
        raw.SQLITE_DROP_TABLE or raw.SQLITE_DROP_INDEX or raw.SQLITE_DROP_VIEW => act.IsMain,
        raw.SQLITE_DELETE => act.IsMain && first is { IsMaster: true },
        raw.SQLITE_UPDATE => act.IsMain && act.IsMaster,
        raw.SQLITE_READ => act.IsMain,
        _ => act.IsPlain,
    };
}
