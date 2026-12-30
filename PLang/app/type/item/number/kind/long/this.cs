namespace app.type.item.number.kind.@long;

/// <summary>The <c>long</c> storage kind — 64-bit signed integer (the number default).</summary>
public sealed class @this : global::app.type.item.number.kind.@this
{
    public @this(global::app.type.@this owner) : base("long", owner) { }
    public override global::app.type.item.number.@this Create(global::app.type.item.@this value) => value.Clr<long>();

    /// <summary>A large one may be written as text: JavaScript rounds a long past 2^53.</summary>
    public override global::app.type.item.@this Read<TReader>(ref TReader r)
    {
        if (r.Peek() != global::app.type.format.TokenKind.String) return (global::app.type.item.number.@this)r.Long();
        return long.TryParse(r.String(), System.Globalization.NumberStyles.AllowLeadingSign,
            System.Globalization.CultureInfo.InvariantCulture, out var value)
            ? (global::app.type.item.number.@this)value : throw new System.FormatException("the text is no long");
    }
}
