using System.Globalization;
using System.Numerics;

namespace app.type.item.number.rule;

/// <summary>A number is <paramref name="step"/> some whole number of times. Asked of the digits as they are written, so 0.3
/// is three times 0.1, which it isn't as a double.</summary>
internal sealed class multipleOf(number.@this step) : global::app.type.rule.@this
{
    internal override string Word => "multipleOf";

    internal override void Check(item.@this sent, item.@this made, global::app.type.schema.make.@this make)
    {
        if (made is number.@this number && !Fits(number)) make.Tell(this, $"must be a multiple of {step}");
    }

    private bool Fits(number.@this number)
    {
        var (value, at) = Digits(number);
        var (of, ofAt) = Digits(step);
        var least = System.Math.Min(at, ofAt);
        return (value * BigInteger.Pow(10, at - least) % (of * BigInteger.Pow(10, ofAt - least))).IsZero;
    }

    // Its digits as a whole number, and the power of ten they are times: 0.35 is 35 and -2.
    private (BigInteger Whole, int Power) Digits(number.@this number)
    {
        var written = ((System.IFormattable)number.BoxedValue).ToString(null, CultureInfo.InvariantCulture);
        var power = 0;
        if (written.IndexOf('E') is var e and >= 0)
        {
            power = int.Parse(written[(e + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
            written = written[..e];
        }
        if (written.IndexOf('.') is var point and >= 0)
        {
            power -= written.Length - point - 1;
            written = written.Remove(point, 1);
        }
        return (BigInteger.Parse(written, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture), power);
    }
}
