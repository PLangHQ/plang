namespace app.type.item.rule;

/// <summary>What the dict a value is in says of it, beside what its field says: <paramref name="type"/>. It asks nothing of
/// the value, the dict's own rules do. Its names are known here, whatever parts apply to the dict.</summary>
internal abstract class outside(global::app.type.@this type) : global::app.type.rule.@this
{
    internal global::app.type.@this Type => type;

    internal override bool IsOutside => true;
}

/// <summary>The dict's <c>if</c> or <c>not</c> asks about it: a value is never made without what it names.</summary>
internal sealed class asked(global::app.type.@this type) : outside(type)
{
    internal override string Word => "if";

    internal override global::app.type.@this? Asks => Type;
}

/// <summary>The dict's <c>then</c> or <c>else</c> says it of the value when it applies: a field it names is one the value may
/// have.</summary>
internal sealed class side(global::app.type.@this type) : outside(type)
{
    internal override string Word => "then";

    internal override IReadOnlyList<global::app.type.@this> Parts { get; } = [type];
}
