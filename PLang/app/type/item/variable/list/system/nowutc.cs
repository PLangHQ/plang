namespace app.type.item.variable.list.system;

/// <summary><c>%NowUtc%</c>: the moment it is read, in UTC.</summary>
internal sealed class nowutc(global::app.type.item.variable.list.@this memory)
    : global::app.data.DynamicData(Called, context => context.Ok(DateTimeOffset.UtcNow), memory.Context,
        memory.Context.App.type.list[typeof(global::app.type.item.datetime.@this)])
{
    /// <summary>The variable's name.</summary>
    internal const string Called = "NowUtc";
}
