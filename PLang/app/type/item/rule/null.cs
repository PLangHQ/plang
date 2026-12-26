namespace app.type.item.rule;

/// <summary>A row of a list, or a value of a dict of one type, may be null (<c>"items": {"type": ["string", "null"]}</c>):
/// it is held as a null of its type, as a field that may be null is.</summary>
internal sealed class @null : global::app.type.rule.@this
{
    internal override string Word => "type";

    internal override item.@this? From(item.@this sent, global::app.type.@this type, global::app.type.schema.make.@this make)
        => sent.IsNull ? new item.@null.@this(type) : sent;
}
