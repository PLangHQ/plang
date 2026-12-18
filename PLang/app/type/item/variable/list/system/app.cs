namespace app.type.item.variable.list.system;

/// <summary><c>%!app%</c>: the app the asker is in, as the app's shortcuts (/system/shortcut/) read their asker's place.</summary>
internal sealed class app : variable
{
    internal override string Called => "!app";

    internal override System.Threading.Tasks.ValueTask<global::app.data.@this> Read(global::app.actor.context.@this context)
        => new(new global::app.data.@this(Called, context.App, context: context));
}
