namespace app.type.item.choice.set.member;

/// <summary>A closed set of an enum's members: its options are the members' names, a symbol names a member.</summary>
public sealed class @this : set.@this
{
    private readonly System.Type _clr;

    internal @this(System.Type clr, global::app.type.@this owner) : base(clr, Declared(clr), owner) => _clr = clr;

    protected override System.Collections.Generic.IReadOnlyList<string>? OwnValues => System.Enum.GetNames(_clr);

    /// <summary>The one member <paramref name="symbol"/> names, in any case and with any space around it, or whose number
    /// it is (an older .pr holds a choice by its number). Several names (<c>a, b</c>) are none of the options, never the
    /// member their numbers add up to.</summary>
    public override object Member(string symbol)
        => (_members ??= Members()).TryGetValue(symbol.Trim(), out var member) ? member
           : throw new System.ArgumentException($"no {Name} '{symbol}'");

    // Each member by its name and by its number, made by the first symbol asked.
    private System.Collections.Generic.Dictionary<string, object>? _members;

    private System.Collections.Generic.Dictionary<string, object> Members()
    {
        var members = new System.Collections.Generic.Dictionary<string, object>(System.StringComparer.OrdinalIgnoreCase);
        foreach (var name in System.Enum.GetNames(_clr))
        {
            var member = System.Enum.Parse(_clr, name);
            members[name] = member;
            members[System.Enum.Format(_clr, member, "D")] = member;
        }
        return members;
    }
}
