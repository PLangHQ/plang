namespace app.type.item.dict.rule;

/// <summary>A dict has no field its schema doesn't name (<c>"additionalProperties": false</c>). Without this rule such a
/// field is left out.</summary>
internal sealed class additionalProperties : global::app.type.rule.@this
{
    internal override string Word => "additionalProperties";
}
