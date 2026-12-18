namespace app.type.item.variable.list.system;

/// <summary><c>%GUID%</c>: a new guid at each read.</summary>
internal sealed class guid : variable
{
    internal override string Called => "GUID";

    internal override System.Threading.Tasks.ValueTask<global::app.data.@this> Read(global::app.actor.context.@this context)
        => new(new global::app.data.@this(Called, System.Guid.NewGuid(), context: context));
}
