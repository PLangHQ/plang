using raw = SQLitePCL.raw;

namespace app.module.db.code.sqlite.allow;

/// <summary>What plang itself does with a database, and no action may: begin a transaction and end it, say how a save is
/// written, keep the table of what Setup has run, and read what tables there are.</summary>
internal sealed record plang : @this
{
    public override string Name => "plang";

    internal override bool IsPlang => true;

    protected override bool Names(act.@this act) => act.Code switch
    {
        raw.SQLITE_TRANSACTION or raw.SQLITE_SELECT => true,
        raw.SQLITE_PRAGMA => act.First?.ToLowerInvariant() is "synchronous" or "table_info",
        raw.SQLITE_CREATE_TABLE or raw.SQLITE_CREATE_INDEX => act.IsMain && act.IsMark,
        raw.SQLITE_INSERT => act.IsMain && (act.IsMark || act.IsMaster),
        raw.SQLITE_UPDATE => act.IsMain && act.IsMaster,
        raw.SQLITE_READ => act.IsMain && (act.IsMark || act.IsMaster || act.First == "pragma_table_info"),
        _ => act.IsPlain,
    };
}
