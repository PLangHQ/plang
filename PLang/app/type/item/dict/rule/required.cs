namespace app.type.item.dict.rule;

/// <summary>The fields a dict must have: each of <paramref name="field"/>.</summary>
internal sealed class @required(IReadOnlyList<string> field) : global::app.type.rule.@this
{
    internal override string Word => "required";

    internal IReadOnlyList<string> Field => field;
}
