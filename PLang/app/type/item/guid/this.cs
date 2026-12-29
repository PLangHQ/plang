namespace app.type.item.guid;

/// <summary>
/// PLang <c>guid</c> value — backed by <see cref="System.Guid"/> (the CLR type
/// the <c>guid</c> name resolves to). A scalar leaf identifier: it carries no
/// sub-structure and rides the wire as its canonical 36-char text form
/// (<c>xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx</c>).
///
/// <para>Behavior (equality, order, truthiness) lives on the wrapper as a
/// <c>: item.@this</c>. Equality/order are by the underlying Guid (Guid's own
/// ordering — deterministic, so <c>sort</c> and <c>if a &gt; b</c> agree).
/// <b>Truthiness policy: the empty guid is falsy</b>, any other is truthy —
/// matching the empty-is-falsy convention of the other scalars.</para>
/// </summary>
[global::app.Attributes.PlangType("guid")]
public sealed partial class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>,
    System.IEquatable<@this>
{
    public static string Shape => "string";

    public System.Guid Value { get; }

    /// <summary>The CLR exit door — the type hands its own backing.</summary>
    internal override object? Clr(System.Type target) => ClrConvert(Value, target);
    public override bool IsLeaf => true;
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter w) { w.Guid(Value); return default; }

    /// <summary>Born holding the app's <c>guid</c> type its maker hands it.</summary>
    public @this(System.Guid value, global::app.type.@this type) : base(type) { Value = value; }

    /// <summary>THE PURE CORE — a <c>guid</c> passes through; a CLR <see cref="System.Guid"/> or a
    /// guid string (canonical/braced/hyphenless) parses into a guid of <paramref name="type"/>; anything else
    /// declines (<c>null</c>). A text-wrapped literal unwraps through <c>Clr&lt;object&gt;()</c>. Shared by the
    /// ICreate courier and comparison coercion.</summary>
    public static @this? Create(object? raw, global::app.type.@this type)
    {
        if (raw is @this self) return self;
        object? value = raw is global::app.type.item.@this rit ? rit.Clr<object>() : raw;
        return value switch
        {
            System.Guid g => new @this(g, type),
            string s when System.Guid.TryParse(s.Trim(), out var v) => new @this(v, type),
            _ => null,
        };
    }

    /// <summary>The ICreate courier face — delegates to the pure core; on decline lands the reason
    /// on <paramref name="data"/> (a string that didn't parse vs a wrong type).</summary>
    public static @this? Create(object? value, global::app.type.@this? type, global::app.data.@this data)
    {
        if (value is @this self) return self;
        // made by the type that asks; with none (a read that names no app) no guid is made
        if (type is not null && Create(value, type) is { } guid) return guid;
        data.Fail((((value as global::app.type.item.@this)?.Clr<object>() ?? value) is string s)
            ? new global::app.error.@this($"Cannot parse '{s}' as guid — expected a 36-char guid (e.g. 550e8400-e29b-41d4-a716-446655440000).", "GuidParseFailed", 400)
            : new global::app.error.@this($"Cannot convert {((value as global::app.type.item.@this)?.Type.Name ?? value?.GetType().Name)} to guid.", "GuidConversionFailed", 400));
        return null;
    }

    // Out to C# only: a guid into plang is made by the app's type. Guid is a value type so `g == null` is
    // unambiguous (matches only @this==@this).
    public static implicit operator System.Guid(@this g) => g.Value;

    public static bool operator ==(@this? a, @this? b) => a is null ? b is null : a.Equals(b);
    public static bool operator !=(@this? a, @this? b) => !(a == b);
    public static bool operator ==(@this? a, System.Guid b) => a is not null && a.Value == b;
    public static bool operator !=(@this? a, System.Guid b) => !(a == b);
    public static bool operator ==(System.Guid a, @this? b) => b == a;
    public static bool operator !=(System.Guid a, @this? b) => !(b == a);

    /// <summary>Bare canonical form (e.g. <c>550e8400-e29b-41d4-a716-446655440000</c>) — the serializer renders this.</summary>
    public override string ToString() => Value.ToString("D", System.Globalization.CultureInfo.InvariantCulture);

    // ---- Truthiness (item): the empty guid is falsy ----
    public override bool IsTruthy() => Value != System.Guid.Empty;

    // ---- Comparison — the value's own behavior (see app.data.Comparison) ----

    /// <summary>Own slot above the date family — a guid was never temporal; a guid-format
    /// text coerces into the guid, not vice versa.</summary>
    public override int Rank => 600;

    /// <summary>Guid ordering in caller order; the other side coerces into guid through
    /// the pure <c>Create</c> core (guid text → guid). Non-coercible → Incomparable.</summary>
    protected override System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(global::app.type.item.@this other, global::app.actor.context.@this context)
    {
        var b = other as @this ?? Create(other, Type);
        if (b is null) return new(global::app.data.Comparison.Incomparable);
        var c = CompareTo(b);
        return new(c < 0 ? global::app.data.Comparison.Less
                 : c > 0 ? global::app.data.Comparison.Greater
                 : global::app.data.Comparison.Equal);
    }

    // the one place two guids are compared
    private int CompareTo(@this other) => Value.CompareTo(other.Value);

    /// <summary>Whether its letters hold the needle's, capitals or not. The needle is read through its value door; one
    /// that holds nothing is in no guid.</summary>
    public override async System.Threading.Tasks.ValueTask<bool> Contains(global::app.data.@this needle)
        => await needle.Value() is { IsNull: false } value && (await Letters(needle.Context))
            .Contains(await value.Letters(needle.Context), System.StringComparison.OrdinalIgnoreCase);

    public bool Equals(@this? other) => other is not null && CompareTo(other) == 0;
    public override bool Equals(object? obj) => Equals(obj as @this);
    // the hash .NET gives a text, over its bytes: it has a key, so one who sends guids can't choose many with one hash
    public override int GetHashCode()
    {
        System.Span<byte> bytes = stackalloc byte[16];
        Value.TryWriteBytes(bytes);
        return string.GetHashCode(System.Runtime.InteropServices.MemoryMarshal.Cast<byte, char>(bytes), System.StringComparison.Ordinal);
    }
}
