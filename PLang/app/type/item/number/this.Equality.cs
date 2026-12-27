using System.Numerics;

namespace app.type.item.number;

/// <summary>
/// Equality + comparison over the tower.
///   <see cref="Equals(@this?)"/> — lenient cross-kind compare in the widest
///     common space (<c>5 == 5L == 5m == 5.0 == 5u</c>).
///   <see cref="ExactEquals"/> — same <see cref="Kind"/> AND exact value.
/// NaN never equals NaN. Integer-valued numbers across kinds share a hash
/// bucket so <c>Equals ⇒ same hash</c> holds for the common case.
/// </summary>
public sealed partial class @this
{
    // ---- Comparison — the value's own behavior (see app.data.Comparison) ----

    /// <summary>Outranks text — `text "10" > 9` compares numerically, not lexically.</summary>
    public override int Rank => 300;

    /// <summary>
    /// Numeric comparison across the tower, in caller order. The other side coerces into
    /// a number through the pure <c>Create</c> core (text "10" → 10); a value that can't
    /// become a number → <see cref="global::app.data.Comparison.Incomparable"/>.
    /// </summary>
    protected override async System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(global::app.type.item.@this other, global::app.actor.context.@this context)
    {
        var b = other as @this ?? Create(other);
        if (b is null) return global::app.data.Comparison.Incomparable;
        var c = CompareTo(b, (await context.Setting.Get<global::app.module.math.setting.@this>()).Equal.Digits.ToInt32());
        return c < 0 ? global::app.data.Comparison.Less
             : c > 0 ? global::app.data.Comparison.Greater
             : global::app.data.Comparison.Equal;
    }

    // Compared at `digits` significant digits when a binary float is in it (0.1 + 0.2's 0.30000000000000004 is 0.3 at 15):
    // each side rounds by itself, then the two compare exactly — a function of each value, so the order stays
    // transitive and a sort stays sound (a tolerance, |a − b| < ε, is not). 0 is exact; integers and decimals are
    // exact already.
    private int CompareTo(@this other, int digits)
    {
        if (digits <= 0 || (Cat != Category.BinaryFloat && other.Cat != Category.BinaryFloat) || IsNaN(this) || IsNaN(other))
            return CompareTo(other);
        return At(digits).CompareTo(other.At(digits));
    }

    // this number as a double rounded to `digits` significant digits
    private double At(int digits)
        => double.Parse(AsDouble().ToString("G" + digits, System.Globalization.CultureInfo.InvariantCulture),
            System.Globalization.CultureInfo.InvariantCulture);

    public bool Equals(@this? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        if (IsNaN(this) || IsNaN(other)) return false;

        if (Cat == Category.Integer && other.Cat == Category.Integer)
            return AsBigInteger() == other.AsBigInteger();

        // No binary float involved (integer/decimal mix) → exact decimal compare.
        if (Cat != Category.BinaryFloat && other.Cat != Category.BinaryFloat)
            return Exact(other) == 0;

        // Binary float involved — compare in double (lossy but never throws).
        return AsDouble() == other.AsDouble();
    }

    public override bool Equals(object? obj) => obj switch
    {
        @this n => Equals(n),
        global::app.type.item.@this it => Create(it) is { } m && Equals(m),
        _ => false,
    };

    public int CompareTo(@this? other)
    {
        if (other is null) return 1;
        if (IsNaN(this)) return IsNaN(other) ? 0 : 1;
        if (IsNaN(other)) return -1;

        if (Cat == Category.Integer && other.Cat == Category.Integer)
            return AsBigInteger().CompareTo(other.AsBigInteger());
        if (Cat != Category.BinaryFloat && other.Cat != Category.BinaryFloat)
            return Exact(other);
        return AsDouble().CompareTo(other.AsDouble());
    }

    // An integer and a decimal, or two decimals: their whole parts, then what is after the point. An integer may be larger
    // than any decimal.
    private int Exact(@this other)
    {
        if (Cat == Category.Decimal && other.Cat == Category.Decimal) return AsDecimal().CompareTo(other.AsDecimal());
        if (Cat == Category.Decimal) return -other.Exact(this);
        var point = other.AsDecimal();
        var whole = System.Math.Truncate(point);
        var order = AsBigInteger().CompareTo((BigInteger)whole);
        return order != 0 ? order : whole.CompareTo(point);
    }

    public int CompareTo(object? obj) => obj switch
    {
        null => 1,
        @this n => CompareTo(n),
        global::app.type.item.@this it when Create(it) is { } m => CompareTo(m),
        _ => throw new System.ArgumentException($"Cannot compare number to {obj.GetType()}"),
    };


    public bool ExactEquals(@this? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        if (Kind != other.Kind) return false;
        if (IsNaN(this) || IsNaN(other)) return false;
        return _value.Equals(other._value);
    }

    // The hash .NET gives a text, over the number's bytes: it has a key of its own in each process, so one who sends numbers
    // can't choose many with one hash, which would make a look among them compare each with all. A whole number a long holds
    // is hashed as one, whatever holds it: 5 is 5.0.
    public override int GetHashCode()
    {
        var whole = _value switch { int number => number, long number => number, _ => (long?)null };
        System.Span<byte> bytes = stackalloc byte[sizeof(long)];
        if (whole == null && TryIntegerValue(this, out var iv))
        {
            if (iv >= long.MinValue && iv <= long.MaxValue) whole = (long)iv;
            // a longer one has as many bytes as it needs, a whole number of characters
            else iv.TryWriteBytes(bytes = new byte[iv.GetByteCount() + 1 & ~1], out _);
        }
        else if (whole == null) System.BitConverter.TryWriteBytes(bytes, AsDouble());
        if (whole is { } held) System.BitConverter.TryWriteBytes(bytes, held);
        return string.GetHashCode(System.Runtime.InteropServices.MemoryMarshal.Cast<byte, char>(bytes), System.StringComparison.Ordinal);
    }

    private static bool TryIntegerValue(@this n, out BigInteger iv)
    {
        iv = BigInteger.Zero;
        switch (n.Cat)
        {
            case Category.Integer:
                iv = n.AsBigInteger(); return true;
            case Category.Decimal:
                var d = n.AsDecimal();
                if (d == System.Math.Truncate(d)) { iv = (BigInteger)d; return true; }
                return false;
            default:
                var f = n.AsDouble();
                if (double.IsNaN(f) || double.IsInfinity(f)) return false;
                if (f != System.Math.Truncate(f)) return false;
                iv = (BigInteger)f; return true;
        }
    }

    private static bool IsNaN(@this n) => n.Cat == Category.BinaryFloat && double.IsNaN(n.AsDouble());
}
