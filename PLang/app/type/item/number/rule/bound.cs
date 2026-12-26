namespace app.type.item.number.rule;

/// <summary>A number is <paramref name="bound"/> or more.</summary>
internal sealed class minimum(number.@this bound) : global::app.type.rule.@this
{
    internal override string Word => "minimum";

    internal override void Check(item.@this sent, item.@this made, global::app.type.schema.make.@this make)
    {
        if (made is number.@this number && number < bound) make.Tell(this, $"must be at least {bound}");
    }
}

/// <summary>A number is <paramref name="bound"/> or less.</summary>
internal sealed class maximum(number.@this bound) : global::app.type.rule.@this
{
    internal override string Word => "maximum";

    internal override void Check(item.@this sent, item.@this made, global::app.type.schema.make.@this make)
    {
        if (made is number.@this number && number > bound) make.Tell(this, $"must be at most {bound}");
    }
}

/// <summary>A number is more than <paramref name="bound"/>.</summary>
internal sealed class exclusiveMinimum(number.@this bound) : global::app.type.rule.@this
{
    internal override string Word => "exclusiveMinimum";

    internal override void Check(item.@this sent, item.@this made, global::app.type.schema.make.@this make)
    {
        if (made is number.@this number && number <= bound) make.Tell(this, $"must be more than {bound}");
    }
}

/// <summary>A number is less than <paramref name="bound"/>.</summary>
internal sealed class exclusiveMaximum(number.@this bound) : global::app.type.rule.@this
{
    internal override string Word => "exclusiveMaximum";

    internal override void Check(item.@this sent, item.@this made, global::app.type.schema.make.@this make)
    {
        if (made is number.@this number && number >= bound) make.Tell(this, $"must be less than {bound}");
    }
}
