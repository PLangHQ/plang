namespace app.type.item.number.kind.@decimal;

/// <summary>The <c>decimal</c> storage kind — 128-bit base-10 float.</summary>
public sealed class @this : global::app.type.item.number.kind.@this
{
    public @this(global::app.type.@this owner) : base("decimal", owner) { }
    public override global::app.type.item.number.@this Create(global::app.type.item.@this value) => value.Clr<decimal>();

    /// <summary>One with many digits may be written as text: JavaScript holds some fifteen.</summary>
    public override global::app.type.item.@this Read<TReader>(ref TReader r)
    {
        if (r.Peek() != global::app.type.format.TokenKind.String) return (global::app.type.item.number.@this)r.Decimal();
        return decimal.TryParse(r.String(), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var value)
            ? (global::app.type.item.number.@this)value : throw new System.FormatException("the text is no decimal");
    }
}
