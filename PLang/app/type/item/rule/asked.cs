namespace app.type.item.rule;

/// <summary>What the <c>if</c> or the <c>not</c> of a dict asks about inside this value, its field:
/// <paramref name="type"/>. It is the dict's rule that tells; this one has the names it asks about kept here, whatever
/// fields the value turns out to have.</summary>
internal sealed class asked(global::app.type.@this type) : global::app.type.rule.@this
{
    internal override string Word => "if";

    internal override global::app.type.@this? Asks => type;
}
