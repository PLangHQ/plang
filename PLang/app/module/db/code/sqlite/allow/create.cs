using raw = SQLitePCL.raw;

namespace app.module.db.code.sqlite.allow;

/// <summary>
/// What <c>db.create</c> may do: make a table, an index or a view in the program's own database. SQLite writes what it
/// made in its own list, and asks about that too; <c>defensive</c> keeps a statement from writing there itself.
/// </summary>
public sealed record create : @this
{
    public override string Name => "create";

    protected override bool Names(act.@this act, act.@this? first) => act.Code switch
    {
        raw.SQLITE_CREATE_TABLE or raw.SQLITE_CREATE_INDEX or raw.SQLITE_CREATE_VIEW => act.IsMain,
        raw.SQLITE_INSERT or raw.SQLITE_UPDATE => act.IsMain && act.IsMaster,
        // an index reads the columns it is on, and is built
        raw.SQLITE_READ or raw.SQLITE_REINDEX => act.IsMain,
        _ => act.IsPlain,
    };

    internal override bool Takes(act.@this? first) => first != null;
}
