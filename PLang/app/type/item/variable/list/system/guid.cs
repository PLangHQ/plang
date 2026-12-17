namespace app.type.item.variable.list.system;

/// <summary><c>%GUID%</c>: a new guid at each read.</summary>
internal sealed class guid(global::app.type.item.variable.list.@this memory)
    : global::app.data.DynamicData("GUID", context => context.Ok(System.Guid.NewGuid()), memory.Context,
        memory.Context.App.type.list[typeof(global::app.type.item.guid.@this)]);
