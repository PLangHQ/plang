using raw = SQLitePCL.raw;

namespace app.module.db.code.sqlite.allow;

/// <summary>What <c>db.upsert</c> may do: add a row to a table in the program's own database, and change the one that is there
/// already, with what a foreign key changes along with it.</summary>
public sealed record upsert : select
{
    public override string Name => "upsert";

    internal override string Written => " It is written: insert into users (id, email, name) values (@id, @email, @name) "
        + "on conflict do update set email=excluded.email, name=excluded.name returning id.";

    protected override bool Names(act.@this act, act.@this? first) => act.Code switch
    {
        raw.SQLITE_INSERT => act.IsRow,
        raw.SQLITE_UPDATE => act.IsRow && act.Trigger == null && first is { Code: raw.SQLITE_INSERT },
        _ => base.Names(act, first),
    };

    internal override bool Takes(act.@this? first) => first != null;
}
