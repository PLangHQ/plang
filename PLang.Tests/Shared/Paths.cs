namespace PLang.Tests;

/// <summary>Paths as a step hands them to an action that takes several (<c>test.discover</c>'s): a list&lt;path&gt;, each
/// resolved by the asker.</summary>
public static class Paths
{
    public static global::app.data.@this<global::app.type.item.list.@this<global::app.type.item.path.@this>> Of(
        global::app.actor.context.@this context, params string[] paths)
        => context.Ok(new global::app.type.item.list.@this<global::app.type.item.path.@this>(
            paths.Select(path => new global::app.data.@this("", global::app.type.item.path.@this.Resolve(path, context), context: context)).ToList(),
            context.App.type.list[typeof(global::app.type.item.list.@this<global::app.type.item.path.@this>)]));
}
