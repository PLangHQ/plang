namespace app.type.item.variable.list.system;

/// <summary><c>%NowUtc%</c>: the moment it is read, in UTC.</summary>
internal sealed class nowutc : variable
{
    internal override string Called => "NowUtc";

    internal override System.Threading.Tasks.ValueTask<global::app.data.@this> Read(global::app.actor.context.@this context)
        => new(new global::app.data.@this(Called, System.DateTimeOffset.UtcNow, context: context));
}
