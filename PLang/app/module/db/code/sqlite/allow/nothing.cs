namespace app.module.db.code.sqlite.allow;

/// <summary>The list of a connection no action is using: every statement is refused.</summary>
public sealed record nothing : @this
{
    public override string Name => "no action";

    public override bool Allows(act.@this act) => false;
}
