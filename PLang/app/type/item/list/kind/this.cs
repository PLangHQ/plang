namespace app.type.item.list.kind;

/// <summary>
/// The list's element kinds, held on list's type: a list names any type as its element
/// (<c>list&lt;path&gt;</c>), so the kind for an element is coined when a list first names it — one per element
/// type, the same object after that — rather than held ahead for every type.
/// </summary>
public sealed class @this : global::app.type.kind.@this<global::app.type.item.list.@this>
{
    private readonly global::app.type.list.@this _types;
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, element.@this> _coined
        = new(System.StringComparer.OrdinalIgnoreCase);

    /// <summary>Coins the element kinds of the types <paramref name="types"/> holds, as kinds of
    /// <paramref name="owner"/> (the app's list).</summary>
    public @this(global::app.type.@this owner, global::app.type.list.@this types) : base("*element", owner) => _types = types;

    /// <summary>The kind of list whose rows are of <paramref name="element"/>: kept when that is a type of the list's app,
    /// by its name alone; one that has a kind or a schema has its own.</summary>
    public override global::app.type.kind.@this? Coin(global::app.type.@this element)
        => !_types.Contains(element.Name) || !ReferenceEquals(_types[element.Name], element) ? new element.@this(Family, element)
            // a value being written asks this: one coined before is answered with nothing made
            : _coined.TryGetValue(element.Name, out var kept) ? kept
            : _coined.GetOrAdd(element.Name, new element.@this(Family, element));
}
