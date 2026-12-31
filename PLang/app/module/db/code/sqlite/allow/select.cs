using raw = SQLitePCL.raw;

namespace app.module.db.code.sqlite.allow;

/// <summary>What <c>db.select</c> may do: read the program's own database. An action that writes rows may read as much, so its
/// list is one of these with what it writes.</summary>
public record select : @this
{
    public override string Name => "select";

    protected override bool Names(act.@this act, act.@this? first) => act.Code switch
    {
        raw.SQLITE_SELECT or raw.SQLITE_RECURSIVE => true,
        raw.SQLITE_READ => act.IsMain,
        _ => act.IsPlain,
    };
}
