namespace app.type.item.dict.kind;

/// <summary>
/// The dict's element kinds, held on dict's type: <c>dict&lt;number&gt;</c> is coined when a dict first names number as
/// what its values are — one per element type, the same object after that. A dict's values are typed as a schema's fields
/// are, by the same closed list; any other name is no element kind.
/// </summary>
internal sealed class @this : global::app.type.kind.@this<global::app.type.item.dict.@this>
{
    private readonly global::app.type.list.@this _types;
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, element.@this> _coined
        = new(System.StringComparer.OrdinalIgnoreCase);

    /// <summary>Coins the element kinds of the types <paramref name="types"/> holds, as kinds of
    /// <paramref name="owner"/> (the app's dict).</summary>
    internal @this(global::app.type.@this owner, global::app.type.list.@this types) : base("*element", owner) => _types = types;

    /// <summary>The kind of dict whose values are of the type <paramref name="name"/>; null when no field may have
    /// it.</summary>
    public override global::app.type.kind.@this? Coin(string name)
        => _types.Contains(name) && global::app.type.schema.field.@this.Takes(_types[name])
            ? _coined.GetOrAdd(_types[name].Name, n => new element.@this(Family, _types[n]))
            : null;
}
