namespace app.type.item.dict.rule;

/// <summary>The fields a dict must have when it has another: those of <paramref name="field"/> under that one's
/// name.</summary>
internal sealed class dependentRequired(IReadOnlyDictionary<string, List<string>> field) : global::app.type.rule.@this
{
    internal override string Word => "dependentRequired";

    internal override void Check(item.@this sent, item.@this made, global::app.type.schema.make.@this make)
    {
        if (made is not dict.@this dict) return;
        foreach (var (has, needs) in field)
        {
            if (!dict.Has(has)) continue;
            foreach (var name in needs)
                if (!dict.Has(name) && !make.IsTold(name)) make.Tell(name, this, $"is required with {has}");
        }
    }
}
