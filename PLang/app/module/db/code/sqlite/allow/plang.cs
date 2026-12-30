using raw = SQLitePCL.raw;

namespace app.module.db.code.sqlite.allow;

/// <summary>What plang itself does with a database, and no action may: begin a transaction and end it, say how a save is
/// written, keep the table of what Setup has run, and read what tables there are and which point to which.</summary>
internal sealed record plang : @this
{
    public override string Name => "plang";

    internal override bool IsPlang => true;

    protected override bool Names(act.@this act, act.@this? first) => act.Code switch
    {
        raw.SQLITE_TRANSACTION or raw.SQLITE_SELECT => true,
        raw.SQLITE_PRAGMA => act.First?.ToLowerInvariant() is "synchronous" or "table_info" or "foreign_key_list",
        raw.SQLITE_CREATE_TABLE or raw.SQLITE_CREATE_INDEX => act.IsMain && act.IsMark,
        raw.SQLITE_INSERT => act.IsMain && (act.IsMark || act.IsMaster),
        raw.SQLITE_UPDATE => act.IsMain && act.IsMaster,
        raw.SQLITE_READ => act.IsMain && (act.IsMark || act.IsMaster || act.First is "pragma_table_info" or "pragma_foreign_key_list"),
        _ => act.IsPlain,
    };
}
