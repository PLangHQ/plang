namespace app.type.item.dict.rule;

/// <summary>The fields a dict must have: each of <paramref name="field"/>.</summary>
internal sealed class @required(IReadOnlyList<string> field) : global::app.type.rule.@this
{
    internal override string Word => "required";

    internal override void Check(dict.@this sent, dict.@this made, IReadOnlySet<string> refused,
        System.Func<string, string> place, global::app.error.validation.list.@this problem)
    {
        foreach (var name in field)
            if (!made.Has(name) && !refused.Contains(name)) problem.Add(place(name), Word, "is required");
    }
}
