namespace app.type.item.variable.list.system;

/// <summary><c>%!context%</c>: the context this memory is.</summary>
internal sealed class context(global::app.type.item.variable.list.@this memory)
    : global::app.data.DynamicData("!context", context => context.Ok(memory.Context), memory.Context);
