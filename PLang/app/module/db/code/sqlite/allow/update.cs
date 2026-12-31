using raw = SQLitePCL.raw;

namespace app.module.db.code.sqlite.allow;

/// <summary>What <c>db.update</c> may do: change rows in the program's own database, the ones a foreign key changes along
/// with them too.</summary>
public sealed record update : select
{
    public override string Name => "update";

    protected override bool Names(act.@this act, act.@this? first)
        => act.Code == raw.SQLITE_UPDATE ? act.IsRow : base.Names(act, first);

    internal override bool Takes(act.@this? first) => first != null;
}
