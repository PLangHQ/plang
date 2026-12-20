namespace app.module.layer;

/// <summary>An app's module list as a program lists it (<c>%!app.module.list%</c>): its rows, each as its registry answers
/// the name, so a module the app holds a layer of is its layer.</summary>
internal sealed class @this(global::app.module.@this registry, global::app.type.@this type)
    : global::app.type.item.list.structure<global::app.module.@this>(type)
{
    public override IEnumerable<global::app.data.@this> Items(global::app.actor.context.@this context)
    {
        foreach (var module in registry.Modules) yield return Element(module, context);
    }

    // the row at the position, resolved as the registry resolves it: O(log n), as a positional read
    internal override global::app.data.@this? At(int index, global::app.actor.context.@this context)
        => Stored(index) is global::app.module.@this module ? Element(registry.Named(module.Name) ?? module, context) : null;
}
