namespace app.type.item.dict.rule;

/// <summary>A dict has no field its schema doesn't name (<c>"additionalProperties": false</c>). Without this rule such a
/// field is left out.</summary>
internal sealed class additionalProperties(IReadOnlySet<string> known) : global::app.type.rule.@this
{
    internal override string Word => "additionalProperties";

    internal override void Check(dict.@this sent, dict.@this made, IReadOnlySet<string> refused,
        System.Func<string, string> place, global::app.error.validation.list.@this problem)
    {
        foreach (var name in sent.KeyNames)
            if (!known.Contains(name)) problem.Add(place(name), Word, "is no field of it");
    }
}
