namespace app.module.identity.type;

/// <summary>
/// The app's identities: the ones in use, the first the one the app signs as, and inside it the archived ones
/// (<see cref="Archived"/>), which no longer sign. Whether an identity is one of them is the list's
/// <c>Contains</c>, each identity comparing itself by its public key.
/// </summary>
public sealed class list : global::app.type.item.list.structure<global::app.module.identity.Identity>,global::app.type.item.ICreate<list>
{
    /// <summary>The identities in use, <paramref name="items"/>, the archived ones <paramref name="archived"/>.</summary>
    public list(IEnumerable<global::app.data.@this> items, global::app.type.item.list.@this<global::app.module.identity.Identity> archived,
        global::app.type.@this type) : base(items, type)
        => Archived = archived;

    /// <summary>The identities the app archived: no longer signing, still the app's.</summary>
    public global::app.type.item.list.@this<global::app.module.identity.Identity> Archived { get; }
}
