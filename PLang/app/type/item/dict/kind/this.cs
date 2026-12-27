namespace app.type.item.dict.kind;

/// <summary>
/// The dict's element kinds, held on dict's type: <c>dict&lt;number&gt;</c> is coined when a dict first names number as
/// what its values are — one per element type, the same object after that. A dict's values are typed as a schema's fields
/// are, by the same closed list; any other name is no element kind.
/// </summary>
internal sealed class @this : global::app.type.kind.@this<global::app.type.item.dict.@this>
{
    private readonly global::app.type.list.@this _types;
    // made by the first dict of one type: an app that has none pays nothing for it
    private System.Collections.Concurrent.ConcurrentDictionary<string, element.@this>? _coined;

    /// <summary>Coins the element kinds of the types <paramref name="types"/> holds, as kinds of
    /// <paramref name="owner"/> (the app's dict).</summary>
    internal @this(global::app.type.@this owner, global::app.type.list.@this types) : base("*element", owner) => _types = types;

    /// <summary>The kind of dict whose values are of <paramref name="element"/>. Declines one no field may have, so there is
    /// no such type, and no dict whose values nobody checks. Kept when that is a type of the dict's app, by its name alone;
    /// one that has a kind or a schema has its own.</summary>
    public override global::app.type.kind.@this? Coin(global::app.type.@this element)
    {
        var isKept = _types.Contains(element.Name) && ReferenceEquals(_types[element.Name], element);
        // a value being written asks this: one coined before is answered with nothing made
        if (isKept && _coined?.TryGetValue(element.Name, out var kept) == true) return kept;
        if (global::app.type.schema.field.@this.Of(element) is not { } field)
        {
            // a list may be of anything: what is refused is what it is of, all the way in
            while (element.kind is item.list.kind.element.@this { Element: var row }) element = row;
            throw new global::app.error.DeclinedException(new global::app.error.@this($"a dict can't be of '{element.Name}'", "TypeInvalid", 400));
        }
        var coined = new element.@this(Family, field);
        return !isKept ? coined
            : System.Threading.LazyInitializer.EnsureInitialized(ref _coined, () => new(System.StringComparer.OrdinalIgnoreCase))
                .GetOrAdd(element.Name, coined);
    }
}
