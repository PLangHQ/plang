using raw = SQLitePCL.raw;

namespace app.module.db.code.sqlite.allow;

/// <summary>What <c>db.delete</c> may do: take rows out of a table in the program's own database, and what a foreign key does
/// along with it: <c>on delete cascade</c> takes rows out of another table, <c>on delete set null</c> updates
/// them.</summary>
public sealed record delete : select
{
    public override string Name => "delete";

    protected override bool Names(act.@this act, act.@this? first) => act.Code switch
    {
        raw.SQLITE_DELETE => act.IsRow,
        raw.SQLITE_UPDATE => act.IsRow && act.Trigger == null && first is { Code: raw.SQLITE_DELETE },
        _ => base.Names(act, first),
    };

    internal override bool Takes(act.@this? first) => first != null;
}
