namespace app.type.item.dict.rule;

/// <summary>A dict has <paramref name="least"/> fields or more, of those that were sent.</summary>
internal sealed class minProperties(int least) : global::app.type.rule.@this
{
    internal override string Word => "minProperties";

    internal override void Check(item.@this sent, item.@this made, global::app.type.schema.make.@this make)
    {
        if (sent is dict.@this dict && dict.KeyNames.Count() < least) make.Tell(this, $"must have at least {least} field{(least == 1 ? "" : "s")}");
    }
}

/// <summary>A dict has <paramref name="most"/> fields or fewer.</summary>
internal sealed class maxProperties(int most) : global::app.type.rule.@this
{
    internal override string Word => "maxProperties";

    internal override void Check(item.@this sent, item.@this made, global::app.type.schema.make.@this make)
    {
        if (sent is dict.@this dict && dict.KeyNames.Count() > most) make.Tell(this, $"must have at most {most} field{(most == 1 ? "" : "s")}");
    }
}
