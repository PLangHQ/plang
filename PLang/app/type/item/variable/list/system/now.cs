namespace app.type.item.variable.list.system;

/// <summary><c>%Now%</c>: the moment it is read, in local time.</summary>
internal sealed class now : variable
{
    internal override string Called => "Now";

    internal override System.Threading.Tasks.ValueTask<global::app.data.@this> Read(global::app.actor.context.@this context)
        => new(new global::app.data.@this(Called, System.DateTimeOffset.Now, context: context));
}
