using raw = SQLitePCL.raw;

namespace app.module.db.code.sqlite.allow;

/// <summary>What <c>db.select</c> may do: read the program's own database.</summary>
public record select : @this
{
    public override string Name => "select";

    public override bool Allows(act.@this act) => act.Code switch
    {
        raw.SQLITE_SELECT or raw.SQLITE_RECURSIVE => true,
        raw.SQLITE_READ => act.IsMain,
        _ => act.IsPlain,
    };
}
