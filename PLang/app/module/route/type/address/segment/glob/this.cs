using Glob = global::app.type.item.path.Glob;

namespace app.module.route.type.address.segment.glob;

/// <summary>A name with a <c>*</c> in it — <c>icon-*.png</c>, or <c>*</c> alone, any one name: a <c>*</c> stands for any
/// characters of the name, whatever the case.</summary>
internal sealed class @this(string text) : segment.@this
{
    private readonly string _text = text.Normalize();
    private readonly Glob _glob = new(text.Normalize(), System.StringComparison.OrdinalIgnoreCase);

    internal override int Rank => _text == "*" ? 4 : 3;

    internal override bool Takes(string name, List<global::app.data.@this> given, global::app.actor.context.@this context) => Covers(name);

    internal override bool Covers(string name) => _glob.Matches(name);

    internal override bool IsSame(segment.@this other)
        => other is @this glob && string.Equals(_text, glob._text, System.StringComparison.OrdinalIgnoreCase);

    /// <summary>Of two such names the one with more written out is the more exact; of two as long, the first by its
    /// characters, so the order they were added in never says.</summary>
    internal override int CompareTo(segment.@this other)
    {
        if (other is not @this glob || Rank != glob.Rank) return base.CompareTo(other);
        var written = glob.Written.CompareTo(Written);
        return written != 0 ? written : string.Compare(_text, glob._text, System.StringComparison.OrdinalIgnoreCase);
    }

    private int Written => _text.Count(c => c != '*');
}
