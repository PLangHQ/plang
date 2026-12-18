namespace app.type.item.variable.list.system;

/// <summary><c>%!context%</c>: the context that reads it.</summary>
internal sealed class context : variable
{
    internal override string Called => "!context";

    internal override System.Threading.Tasks.ValueTask<global::app.data.@this> Read(global::app.actor.context.@this context)
        => new(new global::app.data.@this(Called, context, context: context));
}
