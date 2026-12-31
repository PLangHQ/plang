using number = app.type.item.number.@this;
using guid = app.type.item.guid.@this;
using text = app.type.item.text.@this;
using Variable = app.type.item.variable.@this;

namespace app.module.db.source.name.part;

/// <summary>One part of a data source's name: <paramref name="Text"/> as it is written, which is <paramref name="Variable"/>
/// when it is one.</summary>
internal sealed record @this(string Text, Variable? Variable)
{
    // the longest a value may be, in characters
    private const int Most = 64;

    internal bool IsVariable => Variable != null;

    /// <summary>What a name is kept under says here: the written part in lower case, a <c>%</c> for a variable.</summary>
    internal string Key => IsVariable ? "%" : Text.ToLowerInvariant();

    /// <summary>Whether <paramref name="part"/>, as a step says it, may stand here.</summary>
    internal bool Has(@this part) => IsVariable || !part.IsVariable && Key == part.Key;

    /// <summary>The value it is, for <paramref name="context"/>: a text, a whole number or a guid, by its characters. What
    /// it is written as is a value too. Anything else is thrown, a secret among them, and never shown.</summary>
    internal async ValueTask<string> Value(actor.context.@this context)
    {
        if (Variable == null) return Taken(Text);
        var data = await new data.@this("", Variable, context: context).Settle();
        if (data.Error is { } unread) throw new global::app.error.AppException(unread);
        if (await global::app.type.item.sensitive.@this.In(data) != null) throw Refused("is a secret, and a name is shown");
        var value = await data.Value();
        if (data.Error is { } failed) throw new global::app.error.AppException(failed);
        return value switch
        {
            null or { IsNull: true } => throw Refused("is empty"),
            text { RawText: var characters } => Taken(characters!),
            guid id => Taken(id.Value.ToString("D")),
            number whole => Taken(Whole(whole)),
            _ => throw Refused($"is a {value.Type.Name}"),
        };
    }

    // a number's digits, the same whichever kind of number holds it
    private string Whole(number number)
    {
        // a whole number is one of the kind that has no end, whatever holds it: 5.0 is 5
        if (!number.IsKind("biginteger")) throw Refused("is no whole number");
        var whole = number.Clr<object>() is Half or float or double ? new System.Numerics.BigInteger(number.AsDouble()) : number.AsBigInteger();
        return whole.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    private string Taken(string value) => value.Length switch
    {
        0 => throw Refused("is empty"),
        > Most => throw Refused($"has more than {Most} characters"),
        _ => value,
    };

    private global::app.error.AppException Refused(string why) => new(new Error(
        $"{(IsVariable ? Text : "A part")} in the name of the data source {why}: it is a text, a whole number or a guid, of 1 to {Most} characters.",
        "DataSourceValueRefused", 400));
}
