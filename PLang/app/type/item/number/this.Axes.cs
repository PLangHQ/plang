namespace app.type.item.number;

// The overflow / precision axes for arithmetic. Nested in the number value so they read as
// number.Overflow / number.Precision. Both are settings resolved onto each math action's params
// by the setting cascade; the ops take them as whole values (a.Add(b, overflow, precision)).
public sealed partial class @this
{
    /// <summary>
    /// Integer overflow axis.
    /// <c>Promote</c> (default): compute on a <c>BigInteger</c> carrier, narrow the result to the
    /// smallest kind that holds it — <c>int+int</c> overflow → <c>long</c>. Never wraps.
    /// <c>Throw</c>: strict-width — keep the operand kind; error if the result doesn't fit.
    /// </summary>
    [global::app.Attributes.PlangType("overflow"), global::app.Attributes.Choice]
    public enum Overflow { Promote, Throw }

    /// <summary>
    /// What a calculation with a double and a decimal in it gives (<c>double ⊕ decimal</c>).
    /// <c>Decimal</c> (default): a decimal; a double no decimal holds (NaN, Infinity, too large) stops it.
    /// <c>Double</c>: a double. <c>Error</c>: it stops, since neither holds the other exactly.
    /// </summary>
    [global::app.Attributes.PlangType("precision"), global::app.Attributes.Choice]
    public enum Precision { Error, Double, Decimal }
}
