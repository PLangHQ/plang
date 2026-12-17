namespace app.type.item.variable.list.system;

/// <summary><c>%Now%</c>: the moment it is read, in local time.</summary>
internal sealed class now(global::app.type.item.variable.list.@this memory)
    : global::app.data.DynamicData(Called, context => context.Ok(DateTimeOffset.Now), memory.Context,
        memory.Context.App.type.list[typeof(global::app.type.item.datetime.@this)])
{
    /// <summary>The variable's name.</summary>
    internal const string Called = "Now";
}
