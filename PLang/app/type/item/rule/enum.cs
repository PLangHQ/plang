namespace app.type.item.rule;

/// <summary>A value is one of <paramref name="allowed"/>, its letters as written there.</summary>
internal class @enum(IReadOnlyList<item.@this> allowed) : global::app.type.rule.@this
{
    internal override string Word => "enum";

    internal override void Check(item.@this sent, item.@this made, global::app.type.schema.make.@this make)
    {
        // a text made a date, or another type of its own, is compared as the text it was sent as
        var value = sent is item.text.@this && made is not (item.text.@this or item.number.@this or item.@bool.@this) ? sent : made;
        if (allowed.Contains(value, new global::app.type.rule.same(make.Context))) return;
        // what a secret may be is a secret too
        make.Tell(this, make.Context.App.type.list.schema.IsSecret(made.Type) ? "isn't what the file allows"
            : (allowed.Count == 1 ? "must be " : "must be one of: ") + string.Join(", ", allowed));
    }
}

/// <summary>A value is <paramref name="value"/>, and no other.</summary>
internal sealed class @const(item.@this value) : @enum([value])
{
    internal override string Word => "const";
}
