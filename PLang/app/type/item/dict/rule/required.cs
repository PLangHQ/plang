namespace app.type.item.dict.rule;

/// <summary>The fields a dict must have: each of <paramref name="field"/>.</summary>
internal sealed class @required(IReadOnlyList<string> field) : global::app.type.rule.@this
{
    internal override string Word => "required";

    internal override void Check(item.@this sent, item.@this made, global::app.type.schema.make.@this make)
    {
        if (made is not dict.@this dict) return;
        // one that was sent and refused isn't there either, and is told of already
        foreach (var name in field)
            if (!dict.Has(name) && !make.IsTold(name)) Emptied(name, make);
    }

    internal override void Emptied(string name, global::app.type.schema.make.@this make)
    {
        if (field.Contains(name, StringComparer.OrdinalIgnoreCase)) make.Tell(name, this, "is required");
    }
}
