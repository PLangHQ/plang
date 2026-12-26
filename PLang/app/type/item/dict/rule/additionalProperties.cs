namespace app.type.item.dict.rule;

/// <summary>A dict has no field its schema doesn't name (<c>"additionalProperties": false</c>), nor what it builds on.
/// Without this rule such a field is left out. One that says what the others are has them.</summary>
internal sealed class additionalProperties : global::app.type.rule.@this
{
    internal override string Word => "additionalProperties";

    internal override bool Closes => true;

    // a part that applies to the value may name it
    internal override int Turn => 2;

    internal override void Check(item.@this sent, item.@this made, global::app.type.schema.make.@this make)
    {
        if (sent is not dict.@this dict || made.Type.kind is kind.element.@this) return;
        // two of what it builds on may say so
        foreach (var name in dict.KeyNames)
            if (made.Type.Schema!.Property[name] is null && !make.IsTold(name)) make.Tell(name, this, "is no field of it");
    }
}
