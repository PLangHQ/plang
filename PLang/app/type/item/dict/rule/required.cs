namespace app.type.item.dict.rule;

/// <summary>The fields a dict must have: each of <paramref name="field"/>.</summary>
internal sealed class @required(IReadOnlyList<string> field) : global::app.type.rule.@this
{
    internal override string Word => "required";

    internal override void Check(dict.@this sent, dict.@this made, IReadOnlySet<string>? refused,
        global::app.type.schema.make.@this make)
    {
        foreach (var name in field)
            if (!made.Has(name) && refused?.Contains(name) != true) make.Tell(name, this, "is required");
    }
}
