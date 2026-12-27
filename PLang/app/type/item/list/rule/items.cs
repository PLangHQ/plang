namespace app.type.item.list.rule;

/// <summary>A list has <paramref name="least"/> items or more, of those that were sent.</summary>
internal sealed class minItems(int least) : global::app.type.rule.@this
{
    internal override string Word => "minItems";

    internal override void Check(item.@this sent, item.@this made, global::app.type.schema.make.@this make)
    {
        if (sent is list.@this list && list.CountRaw < least) make.Tell(this, $"must have at least {least} item{(least == 1 ? "" : "s")}");
    }
}

/// <summary>A list has <paramref name="most"/> items or fewer.</summary>
internal sealed class maxItems(int most) : global::app.type.rule.@this
{
    internal override string Word => "maxItems";

    internal override void Check(item.@this sent, item.@this made, global::app.type.schema.make.@this make)
    {
        if (sent is list.@this list && list.CountRaw > most) make.Tell(this, $"must have at most {most} item{(most == 1 ? "" : "s")}");
    }
}

/// <summary>No two items of a list are the same (<c>"uniqueItems": true</c>).</summary>
internal sealed class uniqueItems : global::app.type.rule.@this
{
    internal override string Word => "uniqueItems";

    internal override void Check(item.@this sent, item.@this made, global::app.type.schema.make.@this make)
    {
        if (made is not list.@this list) return;
        // each looked up among those before it, never compared with every one
        var seen = new HashSet<item.@this>(new global::app.type.rule.same(make.Context));
        if (list.Items(make.Context).Any(row => !seen.Add(row.Peek()))) make.Tell(this, "must have no two items the same");
    }
}
