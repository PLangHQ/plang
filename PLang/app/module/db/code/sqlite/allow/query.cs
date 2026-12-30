using raw = SQLitePCL.raw;

namespace app.module.db.code.sqlite.allow;

/// <summary>What <c>db.query</c> may do: what a select may, and read the pragmas that describe a table.</summary>
public sealed record query : select
{
    public override string Name => "query";

    protected override bool Names(act.@this act)
        => act.Code == raw.SQLITE_PRAGMA ? Describes(act.First) : base.Names(act);

    // the pragmas that say what a table is; none of them sets anything, whatever it is given
    private static bool Describes(string? pragma) => pragma?.ToLowerInvariant()
        is "table_info" or "table_xinfo" or "table_list" or "index_list" or "index_info" or "index_xinfo" or "foreign_key_list";
}
