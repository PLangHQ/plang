namespace app.module.route.type.address.segment.word;

/// <summary>A word of an address, as the step writes it: it takes itself, whatever the case.</summary>
internal sealed class @this(string text) : segment.@this
{
    private readonly string _text = text.Normalize();

    internal override int Rank => 0;

    internal override bool Takes(string name, List<global::app.data.@this> given, global::app.actor.context.@this context) => Covers(name);

    internal override bool Covers(string name) => string.Equals(_text, name, System.StringComparison.OrdinalIgnoreCase);

    internal override bool IsSame(segment.@this other)
        => other is @this word && string.Equals(_text, word._text, System.StringComparison.OrdinalIgnoreCase);

    internal override int Hash => System.StringComparer.OrdinalIgnoreCase.GetHashCode(_text);
}
