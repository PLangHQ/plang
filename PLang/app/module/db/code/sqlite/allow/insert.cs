using raw = SQLitePCL.raw;

namespace app.module.db.code.sqlite.allow;

/// <summary>What <c>db.insert</c> may do: add rows to a table in the program's own database, and read what the row says of
/// other tables.</summary>
public sealed record insert : select
{
    public override string Name => "insert";

    protected override bool Names(act.@this act, act.@this? first)
        => act.Code == raw.SQLITE_INSERT ? act.IsRow : base.Names(act, first);

    internal override bool Takes(act.@this? first) => first != null;
}
