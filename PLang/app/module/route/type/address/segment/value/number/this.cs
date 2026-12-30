namespace app.module.route.type.address.segment.value.number;

/// <summary>A number in an address — <c>%id%(number)</c>. One no other kind of number holds is not taken: it is as long as
/// whoever sent it likes, and so is the work of counting with it.</summary>
internal sealed class @this(string name, global::app.type.@this type) : value.@this(name, type)
{
    protected override bool Takes(global::app.type.item.@this value)
        => value is global::app.type.item.number.@this number
           && !number.Kind.Names("biginteger") && double.IsFinite(number.ToDouble());
}
