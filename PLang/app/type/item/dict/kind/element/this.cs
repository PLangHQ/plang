namespace app.type.item.dict.kind.element;

/// <summary>A kind of dict named by its values' type: <c>dict&lt;number&gt;</c> takes any key, and each value is a
/// number.</summary>
internal sealed class @this : global::app.type.kind.@this<global::app.type.item.dict.@this>
{
    /// <summary>The kind for dicts of <paramref name="element"/>, a kind of <paramref name="owner"/> (the app's dict).
    /// An element that has a kind keeps it: this kind's own is the element's.</summary>
    internal @this(global::app.type.@this owner, global::app.type.@this element)
        : base(element.Name, element.kind.IsEmpty ? null : element.kind, owner)
    {
        Element = element;
        Schema = element.Schema;
    }

    /// <summary>The type of each value.</summary>
    internal global::app.type.@this Element { get; }
}
