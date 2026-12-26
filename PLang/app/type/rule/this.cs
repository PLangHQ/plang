namespace app.type.rule;

/// <summary>A rule of a schema, one class for each of the words a schema writes. It lives under the type it is
/// about.</summary>
internal abstract class @this
{
    /// <summary>The word a schema writes it with (<c>required</c>).</summary>
    internal abstract string Word { get; }

    /// <summary>What a value of <paramref name="type"/> is made of when <paramref name="sent"/> came: that itself, unless
    /// this rule says otherwise. One that takes no such value tells <paramref name="make"/> why, and answers null.</summary>
    internal virtual item.@this? From(item.@this sent, global::app.type.@this type, schema.make.@this make) => sent;

    /// <summary>Tells <paramref name="make"/>, the walk, when the value it stands at breaks this rule:
    /// <paramref name="sent"/> is the value as it came, <paramref name="made"/> what was made of it. A rule that is only
    /// about what a value is made of has nothing to tell.</summary>
    internal virtual void Check(item.@this sent, item.@this made, schema.make.@this make) { }

    /// <summary>Where it stands among a schema's rules, which are put in order when the schema is made: 0 with what the value is by itself, 1 for one that has parts of the schema apply to it, 2
    /// once those are known.</summary>
    internal virtual int Turn => 0;

    /// <summary>What <paramref name="sent"/>, the value as it came to be a <paramref name="type"/>, is besides: made by the
    /// part of the schema that this rule has apply to it; null for none. It is asked once the value is made, and may read
    /// what is in it, so it is waited for.</summary>
    internal virtual System.Threading.Tasks.ValueTask<item.@this?> Part(item.@this sent, global::app.type.@this type,
        schema.make.@this make) => default;

    /// <summary>The parts of the schema that this rule may have apply to a value, and give it their fields.</summary>
    internal virtual System.Collections.Generic.IReadOnlyList<global::app.type.@this> Parts => [];

    /// <summary>Tells <paramref name="make"/> when the field <paramref name="name"/>, of the dict the walk stands at, may not
    /// be emptied, whatever else the dict holds.</summary>
    internal virtual void Emptied(string name, schema.make.@this make) { }
}
