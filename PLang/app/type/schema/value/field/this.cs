namespace app.type.schema.value.field;

/// <summary>The schema of a field in one value's: it says what that of <paramref name="type"/> does, which the field was put
/// together as, and stands where <paramref name="on"/> does, the schema of that field whichever parts apply. Its own fields
/// stand where that one's do.</summary>
internal sealed class @this(global::app.type.@this type, schema.@this on) : schema.@this(on.Place, on)
{
    // found at the first ask, since a type may have itself in it
    private protected override property.list.@this Fields => _property ??= on.Stand(type.Schema!.Property);

    private property.list.@this? _property;

    internal override global::app.type.rule.@this[] Rule => type.Schema!.Rule;
    internal override bool Nullable => type.Schema!.Nullable;
    internal override schema.@this[] All => type.Schema!.All;
    internal override whole.@this.Known? Known => type.Schema!.Known;

    internal override global::app.type.@this Unplaced(global::app.type.@this _) => type;
}
