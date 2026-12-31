using raw = SQLitePCL.raw;

namespace app.module.db.code.sqlite.allow;

/// <summary>What <c>db.execute</c> may do: add, change and take out rows in the program's own database. It makes
/// nothing.</summary>
public sealed record execute : select
{
    public override string Name => "execute";

    protected override bool Names(act.@this act, act.@this? first)
        => act.Code is raw.SQLITE_INSERT or raw.SQLITE_UPDATE or raw.SQLITE_DELETE ? act.IsRow : base.Names(act, first);

    internal override bool Takes(act.@this? first) => first != null;
}
