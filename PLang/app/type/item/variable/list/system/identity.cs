namespace app.type.item.variable.list.system;

/// <summary><c>%Identity%</c>: who the asking actor acts for, as its start set it; empty when nobody did, never the
/// app's own.</summary>
internal sealed class identity(global::app.type.item.variable.list.@this memory)
    : global::app.data.DynamicData(Called, context => context.Ok(context.Actor.Identity), memory.Context)
{
    /// <summary>The variable's name.</summary>
    internal const string Called = "Identity";
}
