namespace app.type.item.dict.rule;

/// <summary>A dict has no field its schema doesn't name (<c>"additionalProperties": false</c>). Without this rule such a
/// field is left out.</summary>
internal sealed class additionalProperties(IReadOnlySet<string> known) : global::app.type.rule.@this
{
    internal override string Word => "additionalProperties";

    internal override void Check(item.@this sent, item.@this made, global::app.type.schema.make.@this make)
    {
        if (sent is not dict.@this dict) return;
        foreach (var name in dict.KeyNames)
            if (!known.Contains(name)) make.Tell(name, this, "is no field of it");
    }
}
