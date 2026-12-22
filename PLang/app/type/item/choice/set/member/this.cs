namespace app.type.item.choice.set.member;

/// <summary>A closed set of an enum's members: its options are the members' names, a symbol names a member.</summary>
public sealed class @this : set.@this
{
    private readonly System.Type _clr;

    internal @this(System.Type clr, global::app.type.@this owner) : base(clr, Declared(clr), owner) => _clr = clr;

    protected override System.Collections.Generic.IReadOnlyList<string>? OwnValues => System.Enum.GetNames(_clr);

    /// <summary>The one member <paramref name="symbol"/> names, in any case, or whose number it is (an older .pr holds a
    /// choice by its number). Several names (<c>a, b</c>) are none of the options, never the member their numbers add up
    /// to.</summary>
    public override object Member(string symbol)
        => System.Enum.GetValues(_clr).Cast<object>().FirstOrDefault(member =>
               string.Equals(System.Enum.GetName(_clr, member), symbol, System.StringComparison.OrdinalIgnoreCase)
               || System.Enum.Format(_clr, member, "D") == symbol)
           ?? throw new System.ArgumentException($"no {Name} '{symbol}'");
}
