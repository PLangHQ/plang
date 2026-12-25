namespace app.error.validation;

/// <summary>One thing wrong with a value that was to be made a type: where it is, the rule it breaks, and what it must be.
/// It never says what was sent, which could be a password.</summary>
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>Made where a value is refused, with no app at hand, so it holds a type built from the class.</summary>
    protected internal override global::app.type.@this Type => new(typeof(@this));

    /// <summary>Plang's own: a program reads one off an error, and never names its type.</summary>
    public static bool Internal => true;

    internal @this(string field, string rule, string message)
    {
        Field = field;
        Rule = rule;
        Message = message;
    }

    /// <summary>Where it is, from the value's root (<c>items[2].count</c>, <c>[1].id</c>); empty for the value itself.</summary>
    [global::app.LlmBuilder, global::app.Out, global::app.Store]
    public string Field { get; }

    /// <summary>The schema's word for the rule (<c>required</c>, <c>type</c>).</summary>
    [global::app.LlmBuilder, global::app.Out, global::app.Store]
    public string Rule { get; }

    /// <summary>What it must be, as words that follow the field's name (<c>must be a whole number</c>).</summary>
    [global::app.LlmBuilder, global::app.Out, global::app.Store]
    public string Message { get; }

    public override string ToString() => Field.Length == 0 ? $"it {Message}" : $"{Field} {Message}";
}
