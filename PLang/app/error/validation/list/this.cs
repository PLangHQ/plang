namespace app.error.validation.list;

/// <summary>What is wrong with a value that was to be made a type, in the order it was found: 100 at most, and whether
/// there was more.</summary>
public sealed class @this : global::app.type.item.list.bare.@this<global::app.error.validation.@this>
{
    /// <summary>Plang's own: a program reads it off an error, and never names its type.</summary>
    public static new bool Internal => true;

    internal @this() : base(new global::app.type.@this(typeof(@this))) { }

    private const int Most = 100;

    // Whether something was wrong after the last one held.
    private bool _more;

    /// <summary>Takes one more in; past the most it holds, only that there are more.</summary>
    internal void Add(string field, string rule, string message)
    {
        if (CountRaw < Most) Add(new global::app.error.validation.@this(field, rule, message));
        else _more = true;
    }

    /// <summary>The same problems, of a value that stands at <paramref name="place"/> in another.</summary>
    internal @this At(string place)
    {
        var list = new @this { _more = _more };
        foreach (var problem in Items())
            list.Add(place + (problem.Field.Length == 0 || problem.Field[0] == '[' ? "" : ".") + problem.Field, problem.Rule, problem.Message);
        return list;
    }

    /// <summary>The list itself: a program reads the problems as <c>%!error.validation.list%</c>.</summary>
    [global::app.LlmBuilder]
    public @this list => this;

    public override string ToString() => string.Join("; ", Items()) + (_more ? $"; and more, after these {Most}" : "");
}
