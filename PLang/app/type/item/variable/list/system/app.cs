namespace app.type.item.variable.list.system;

/// <summary><c>%!app%</c>: the app this memory is in, as the app's shortcuts (/system/shortcut/) read their asker's place.</summary>
internal sealed class app(global::app.type.item.variable.list.@this memory)
    : global::app.data.DynamicData(Called, context => context.Ok(memory.Context.App), memory.Context)
{
    /// <summary>The variable's name.</summary>
    internal const string Called = "!app";
}
