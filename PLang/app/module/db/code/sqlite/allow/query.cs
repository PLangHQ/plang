using raw = SQLitePCL.raw;

namespace app.module.db.code.sqlite.allow;

/// <summary>What <c>db.query</c> may do: what a select may, and read the pragmas that describe a table.</summary>
public sealed record query : select
{
    public override string Name => "query";

    protected override bool Names(act.@this act, act.@this? first)
        => act.Code == raw.SQLITE_PRAGMA ? act.IsMain && Describes(act.First) : base.Names(act, first);

    // the pragmas that say what a table is; none of them sets anything, whatever it is given. The one that lists every
    // table isn't here: it names plang's own.
    private static bool Describes(string? pragma) => pragma?.ToLowerInvariant()
        is "table_info" or "table_xinfo" or "index_list" or "index_info" or "index_xinfo" or "foreign_key_list";
}
