namespace app.type.schema.value;

/// <summary>The schema of one value of <paramref name="said"/>, which has the fields <paramref name="property"/> and the rules
/// <paramref name="rule"/>: those of the parts that applied to the value too. The value is one of <paramref name="all"/>. It
/// stands where <paramref name="said"/> does.</summary>
internal sealed class @this(schema.@this said, property.list.@this property, global::app.type.rule.@this[] rule, schema.@this[] all)
    : schema.@this(said.Place, said)
{
    internal override schema.@this Said { get; } = said.Said;
    private protected override property.list.@this Fields { get; } = property;
    internal override global::app.type.rule.@this[] Rule { get; } = rule;
    internal override bool Nullable => false;
    internal override schema.@this[] All { get; } = all;
}
