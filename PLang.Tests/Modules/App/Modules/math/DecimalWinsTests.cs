using number = global::app.type.item.number.@this;

namespace PLang.Tests.App.Modules.math;

/// <summary>A decimal and a double in one calculation give a decimal, in either order. A step that asks for
/// <c>double</c> gets one, and one that asks to be stopped is stopped.</summary>
public class DecimalWinsTests : variable.NeverSetFixture
{
    private async Task<global::app.data.@this> Calculate(string action, number a, number b, string precision = "")
    {
        await Ctx.Variable.Set("a", a);
        await Ctx.Variable.Set("b", b);
        var asked = precision == "" ? "" : $", Precision=\"{precision}\"";
        return await Run($"math.{action}(A=%a%, B=%b%{asked}); variable.set(Name=%r%, Value=%!data%)");
    }

    private async Task<number> Answer() => (number)(await (await Ctx.Variable.Get("r")).Value())!;

    private async Task IsDecimal(number answer, decimal expected)
    {
        await Assert.That(answer.Kind.Name).IsEqualTo("decimal");
        await Assert.That((decimal)answer.BoxedValue).IsEqualTo(expected);
    }

    // ── 14: the decimal is 0.1, the double 0.2; then the double first ──

    [Test]
    [Arguments("add", "0.3", "0.3")]
    [Arguments("subtract", "-0.1", "0.1")]
    [Arguments("multiply", "0.02", "0.02")]
    [Arguments("divide", "0.5", "2")]
    [Arguments("modulo", "0.1", "0")]
    public async Task ADecimalAndADouble_GiveADecimal_InEitherOrder(string action, string decimalFirst, string doubleFirst)
    {
        foreach (var (a, b, expected) in new[] { ((number)0.1m, (number)0.2d, decimalFirst), ((number)0.2d, (number)0.1m, doubleFirst) })
        {
            var result = await Calculate(action, a, b);
            await Assert.That(result.Success).IsTrue().Because(Why(result));
            await IsDecimal(await Answer(), decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    [Test]
    [Arguments("add")]
    [Arguments("subtract")]
    [Arguments("multiply")]
    [Arguments("divide")]
    [Arguments("modulo")]
    public async Task AskedForADouble_GivesADouble(string action)
    {
        var result = await Calculate(action, 0.1m, 0.2d, "Double");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That((await Answer()).Kind.Name).IsEqualTo("double");
    }

    [Test]
    [Arguments("add")]
    [Arguments("subtract")]
    [Arguments("multiply")]
    [Arguments("divide")]
    [Arguments("modulo")]
    public async Task AskedToStop_Stops(string action)
    {
        var result = await Calculate(action, 0.1m, 0.2d, "Error");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsEqualTo("PrecisionMixRequiresChoice").Because(result.Error.Message);
    }

    [Test]
    public async Task TheCSharpOperators_GiveADecimal_InEitherOrder()
    {
        number d = 0.1m, f = 0.2d;

        await IsDecimal(d + f, 0.3m);
        await IsDecimal(f + d, 0.3m);
        await IsDecimal(d - f, -0.1m);
        await IsDecimal(f - d, 0.1m);
        await IsDecimal(d * f, 0.02m);
        await IsDecimal(f * d, 0.02m);
        await IsDecimal(d / f, 0.5m);
        await IsDecimal(f / d, 2m);
        await IsDecimal(d % f, 0.1m);
        await IsDecimal(f % d, 0m);
    }

    // ── 15: a double no decimal can hold ──

    [Test]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.NegativeInfinity)]
    [Arguments(1e300)]
    public async Task ADoubleNoDecimalHolds_IsPlangsOwnError(double value)
    {
        foreach (var (a, b) in new[] { ((number)0.1m, (number)value), ((number)value, (number)0.1m) })
        {
            var result = await Calculate("add", a, b);

            await Assert.That(result.Success).IsFalse();
            await Assert.That(result.Error!.Key).IsNotEqualTo("PrecisionMixRequiresChoice").Because(result.Error.Message);
            await Assert.That(result.Error.Key).IsNotEmpty();
            // .NET's own words for it
            await Assert.That(result.Error.Message).DoesNotContain("too large or too small for a Decimal");
            await Assert.That(result.Error.Message.ToLowerInvariant()).Contains("decimal");
        }
    }

    // ── 16: power ──

    private async Task<global::app.data.@this> Power(number @base, number exponent, string option = "")
    {
        await Ctx.Variable.Set("a", @base);
        await Ctx.Variable.Set("b", exponent);
        return await Run($"math.power(Base=%a%, Exponent=%b%{option}); variable.set(Name=%r%, Value=%!data%)");
    }

    [Test]
    [Arguments("2", "1.5", "2.25")]
    [Arguments("2", "1.5", "0.4444444444444444444444444444", true)]
    [Arguments("0.5", "4", "2")]
    public async Task ADecimalBase_GivesADecimal(string exponent, string @base, string expected, bool negative = false)
    {
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        var power = decimal.Parse(exponent, culture) * (negative ? -1 : 1);
        number by = power == Math.Truncate(power) ? (number)(int)power : (number)power;

        var result = await Power(decimal.Parse(@base, culture), by);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        var answer = await Answer();
        await Assert.That(answer.Kind.Name).IsEqualTo("decimal");
        // a whole exponent is exact; the others are held to what a double computes them to
        await Assert.That(Math.Abs((decimal)answer.BoxedValue - decimal.Parse(expected, culture))).IsLessThan(0.000000000001m);
    }

    [Test]
    public async Task ADecimalExponent_OfADoubleBase_GivesADecimal()
    {
        var result = await Power(4d, 0.5m);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await IsDecimal(await Answer(), 2m);
    }

    [Test]
    [Arguments("Error", null)]
    [Arguments("Double", "double")]
    [Arguments("Decimal", "decimal")]
    public async Task ADecimalToADouble_IsWhatThePrecisionSays(string precision, string? kind)
    {
        var result = await Power(1.5m, 2d, $", Precision=\"{precision}\"");

        await Assert.That(result.Success).IsEqualTo(kind != null).Because(Why(result));
        if (kind == null) await Assert.That(result.Error!.Key).IsEqualTo("PrecisionMixRequiresChoice");
        else await Assert.That((await Answer()).Kind.Name).IsEqualTo(kind);
    }

    [Test]
    [Arguments("")]
    [Arguments(", Precision=\"Decimal\"")]
    public async Task ANegativeExponent_WithNoDecimal_StaysADouble(string option)
    {
        var result = await Power(2, -1, option);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        var answer = await Answer();
        await Assert.That(answer.Kind.Name).IsEqualTo("double");
        await Assert.That((double)answer.BoxedValue).IsEqualTo(0.5);
    }
}
