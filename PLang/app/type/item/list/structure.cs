namespace app.type.item.list;

/// <summary>
/// A program's structure: a list changed where it stands (a goal's steps, an app's goals, the actors, a module layer),
/// shared, never copied. A change to it is made in it, and a list it joins reads it in place, as it grows. Every list
/// that is a program's structure is one of these; a plain list or a <c>list&lt;T&gt;</c> is a value, which never changes.
/// Not a plang type of its own: each structure is its own type.
/// </summary>
public abstract class structure<T> : @this<T>
    where T : global::app.type.item.@this, global::app.type.item.ICreate<T>
{
    /// <summary>An empty structure, born holding <paramref name="type"/>.</summary>
    protected structure(global::app.type.@this type) : base(type) { }

    /// <summary>A structure of <paramref name="items"/>, in order.</summary>
    protected structure(System.Collections.Generic.IEnumerable<global::app.data.@this> items, global::app.type.@this type) : base(items, type) { }

    /// <summary>A structure of <paramref name="values"/>, in order.</summary>
    protected structure(System.Collections.Generic.IEnumerable<global::app.type.item.@this> values, global::app.type.@this type) : base(values, type) { }

    /// <summary>A program node's structure over <paramref name="backing"/> — shared across runs, so it stores no context.</summary>
    protected structure(System.Collections.Generic.List<object?> backing, global::app.type.@this type) : base(backing, type) { }

    /// <summary>Born without a type — the type list alone (see the list's overload).</summary>
    private protected structure(System.Collections.Generic.List<object?> backing) : base(backing) { }

    /// <summary>Adopts another list's rows.</summary>
    protected structure(global::app.type.item.list.@this source, global::app.type.@this type) : base(source, type) { }

    /// <summary>A structure is itself: a change to it is made in it (Change swaps the rows in). O(1).</summary>
    private protected override global::app.type.item.list.@this Holding(Held held) => this;

    /// <summary>A structure joins a list as one chunk, read in place as it grows. O(1).</summary>
    private protected override System.Collections.Immutable.ImmutableList<object?> Joined
        => System.Collections.Immutable.ImmutableList.Create<object?>(new Chunk(this));
}
