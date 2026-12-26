namespace app.type.item.text.rule;

/// <summary>A text has <paramref name="least"/> characters or more.</summary>
internal sealed class minLength(int least) : @this
{
    internal override string Word => "minLength";
    protected override string Must => $"must have at least {least} character{(least == 1 ? "" : "s")}";
    // a character outside the first plane is one, though C# holds it as two
    protected override bool Fits(string text) => text.EnumerateRunes().Count() >= least;
}

/// <summary>A text has <paramref name="most"/> characters or fewer.</summary>
internal sealed class maxLength(int most) : @this
{
    internal override string Word => "maxLength";
    protected override string Must => $"must have at most {most} character{(most == 1 ? "" : "s")}";
    protected override bool Fits(string text) => text.EnumerateRunes().Count() <= most;
}
