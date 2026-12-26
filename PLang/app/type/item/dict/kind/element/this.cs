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

    /// <summary>Whether a value may be anything (<c>"additionalProperties": true</c>).</summary>
    internal bool IsAny => Element is { Polymorphic: true, Schema: null };

    /// <summary>The value <paramref name="name"/> of a dict that doesn't hold it: empty, holding the type each value has.
    /// Null when that says nothing of a value: a name nobody sent is then no name of the dict's.</summary>
    internal global::app.data.@this? Unsent(string name, global::app.actor.context.@this context)
        => IsAny ? null : global::app.data.@this.NotFound(name, Element, context);
}
