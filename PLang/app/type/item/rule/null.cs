namespace app.type.item.rule;

/// <summary>A row of a list, or a value of a dict of one type, may be null (<c>"items": {"type": ["string", "null"]}</c>):
/// it is held, as a field that may be null is.</summary>
internal sealed class @null : global::app.type.rule.@this
{
    internal override string Word => "type";

    internal override void Check(item.@this sent, item.@this made, global::app.type.schema.make.@this make) { }
}
