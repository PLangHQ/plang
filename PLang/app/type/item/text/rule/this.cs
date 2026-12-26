namespace app.type.item.text.rule;

/// <summary>A rule about a text's characters. It looks at the text as it was sent, also when a type is made of it
/// (<c>"format": "date-time"</c>).</summary>
internal abstract class @this : global::app.type.rule.@this
{
    /// <summary>Whether <paramref name="text"/> keeps the rule.</summary>
    protected abstract bool Fits(string text);

    /// <summary>What a text must be, for one who sent something else.</summary>
    protected abstract string Must { get; }

    internal override void Check(item.@this sent, item.@this made, global::app.type.schema.make.@this make)
    {
        // a number sent for a text is the text made of it. A date the program holds was never a text, and has no characters
        var text = (sent as text.@this ?? made as text.@this)?.RawText ?? (made as sensitive.@this)?.Characters;
        if (text != null && !Fits(text)) make.Tell(this, Must);
    }
}
