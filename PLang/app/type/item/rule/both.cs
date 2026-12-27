namespace app.type.item.rule;

/// <summary>Two parts that apply to a value say it is a <paramref name="one"/> and a <paramref name="other"/>, and no value is
/// both: whatever was sent breaks it.</summary>
internal sealed class both(global::app.type.@this one, global::app.type.@this other) : global::app.type.rule.@this
{
    internal override string Word => "type";

    internal override void Check(item.@this sent, item.@this made, global::app.type.schema.make.@this make)
        => make.Tell(this, $"must be both {one.Face} and {other.Face}, and no value is");
}
