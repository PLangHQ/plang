namespace app.type.rule;

/// <summary>A rule of a schema, one class for each of the words a schema writes. It lives under the type it is
/// about.</summary>
internal abstract class @this
{
    /// <summary>The word a schema writes it with (<c>required</c>).</summary>
    internal abstract string Word { get; }

    /// <summary>What a value of <paramref name="type"/> is made of when <paramref name="sent"/> came: that itself, unless
    /// this rule says otherwise; null when it may not be made of it. Nothing is made of a null, unless a rule takes
    /// it.</summary>
    internal virtual item.@this? From(item.@this sent, global::app.type.@this type, schema.make.@this make) => sent.IsNull ? null : sent;

    /// <summary>Tells <paramref name="make"/>, the walk, when the value it stands at breaks this rule:
    /// <paramref name="sent"/> is the value as it came, <paramref name="made"/> what was made of it. A rule that is only
    /// about what a value is made of has nothing to tell.</summary>
    internal virtual void Check(item.@this sent, item.@this made, schema.make.@this make) { }
}
