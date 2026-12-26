namespace app.type.item.datetime;

/// <summary>
/// PLang <c>datetime</c> value — backed by <see cref="System.DateTimeOffset"/>
/// (the wire is tz-aware end to end). Accepts a CLR <see cref="System.DateTime"/>
/// on construction (the type map aliases <c>DateTime → datetime</c>).
///
/// <para>Behavior (compare, equality, parts) lives on the wrapper as a
/// <c>: item.@this</c>, so the <c>is DateTimeOffset</c> consumer-switches
/// collapse into method calls. Order is chronological by instant; equality is
/// same-instant; the bare wire form is ISO round-trip (<c>"o"</c>).</para>
/// </summary>
[global::app.Attributes.PlangType("datetime")]
public sealed partial class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>,
    System.IEquatable<@this>
{
    public static string Shape => "string";

    public System.DateTimeOffset Value { get; }

    /// <summary>The CLR exit door — the type hands its own backing.</summary>
    internal override object? Clr(System.Type target) => ClrConvert(Value, target);
    public override bool IsLeaf => true;
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter w) { w.DateTimeOffset(Value); return default; }

    public @this(System.DateTimeOffset value, global::app.type.@this type) : base(type) { Value = value; }

    /// <summary>THE PURE CORE — a <c>datetime</c> passes through; a DateTimeOffset/DateTime or an
    /// ISO-8601 string parses (<see cref="Parse"/>), each born holding <paramref name="type"/>; anything else
    /// declines (<c>null</c>). Shared by the ICreate courier and comparison coercion.</summary>
    public static @this? Create(object? raw, global::app.type.@this type)
    {
        if (raw is @this self) return self;
        object? value = raw is global::app.type.item.@this rit ? rit.Clr<object>() : raw;
        return value switch
        {
            System.DateTimeOffset dto => new @this(dto, type),
            System.DateTime dt => new @this(new System.DateTimeOffset(dt), type),
            string s => Parse(s, type),
            _ => null,
        };
    }

    /// <summary>A text written in the datetime's one standard form, ISO 8601 with its <c>T</c>
    /// (<c>2026-01-01T10:00</c>, <c>2026-01-01T10:00:00</c>), an optional fraction of a second and an optional
    /// offset or <c>Z</c>.</summary>
    internal static bool IsStandard(string text)
        => System.DateTimeOffset.TryParseExact(text,
            ["yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd'T'HH:mmK", "yyyy-MM-dd'T'HH:mm:ss", "yyyy-MM-dd'T'HH:mm:ssK",
             "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK"],
            System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _);

    /// <summary>The ICreate courier face — delegates to the pure core; on decline lands the reason
    /// on <paramref name="data"/> (a bad ISO string vs a wrong type).</summary>
    public static @this? Create(object? value, global::app.type.@this? type, global::app.data.@this data)
    {
        // held as it is, unless a schema's type asks: then born again holding that
        if (value is @this self) return type?.Schema == null || self.Is(type) ? self : new @this(self.Value, type);
        if (type is not null && Create(value, type) is { } datetime) return datetime;
        data.Fail((((value as global::app.type.item.@this)?.Clr<object>() ?? value) is string s)
            ? new global::app.error.@this($"Cannot parse '{s}' as datetime — expected ISO-8601 (e.g. 2024-03-15T10:30:00+00:00).", "DateTimeParseFailed", 400)
            : new global::app.error.@this($"Cannot convert {((value as global::app.type.item.@this)?.Type.Name ?? value?.GetType().Name)} to datetime.", "DateTimeConversionFailed", 400));
        return null;
    }

    /// <summary>Accepts a CLR <see cref="System.DateTime"/> — stored as an offset.</summary>
    public @this(System.DateTime value, global::app.type.@this type) : this(new System.DateTimeOffset(value), type) { }

    // ---- Parts: each a plang value (%now.year%, %now.weekday%) ----
    // each part is the carrier the asker's context births, its value made by the app's type for it
    [LlmBuilder] public global::app.data.@this<global::app.type.item.number.@this> Year(global::app.actor.context.@this context)
        => global::app.data.@this<global::app.type.item.number.@this>.From(context.Ok(Value.Year));
    [LlmBuilder] public global::app.data.@this<global::app.type.item.number.@this> Month(global::app.actor.context.@this context)
        => global::app.data.@this<global::app.type.item.number.@this>.From(context.Ok(Value.Month));
    [LlmBuilder] public global::app.data.@this<global::app.type.item.number.@this> Day(global::app.actor.context.@this context)
        => global::app.data.@this<global::app.type.item.number.@this>.From(context.Ok(Value.Day));
    [LlmBuilder] public global::app.data.@this<global::app.type.item.number.@this> Hour(global::app.actor.context.@this context)
        => global::app.data.@this<global::app.type.item.number.@this>.From(context.Ok(Value.Hour));
    [LlmBuilder] public global::app.data.@this<global::app.type.item.number.@this> Minute(global::app.actor.context.@this context)
        => global::app.data.@this<global::app.type.item.number.@this>.From(context.Ok(Value.Minute));
    [LlmBuilder] public global::app.data.@this<global::app.type.item.number.@this> Second(global::app.actor.context.@this context)
        => global::app.data.@this<global::app.type.item.number.@this>.From(context.Ok(Value.Second));
    [LlmBuilder] public global::app.data.@this<global::app.type.item.number.@this> Millisecond(global::app.actor.context.@this context)
        => global::app.data.@this<global::app.type.item.number.@this>.From(context.Ok(Value.Millisecond));
    [LlmBuilder] public global::app.data.@this<global::app.type.item.number.@this> Ticks(global::app.actor.context.@this context)
        => global::app.data.@this<global::app.type.item.number.@this>.From(context.Ok(Value.Ticks));

    /// <summary>The day of the week by its name (<c>Monday</c>).</summary>
    [LlmBuilder] public global::app.data.@this<global::app.type.item.text.@this> Weekday(global::app.actor.context.@this context)
        => global::app.data.@this<global::app.type.item.text.@this>.From(context.Ok(Value.DayOfWeek.ToString()));

    // Compound parts carry their own plang type: the calendar day is a `date`, the
    // wall-clock time a `time`, the zone offset a `duration`.
    [LlmBuilder] public global::app.type.item.date.@this Date(global::app.actor.context.@this context)
        => new(System.DateOnly.FromDateTime(Value.Date), context.App.type.list[typeof(global::app.type.item.date.@this)]);
    [LlmBuilder] public global::app.type.item.time.@this Time(global::app.actor.context.@this context)
        => new(System.TimeOnly.FromTimeSpan(Value.TimeOfDay), context.App.type.list[typeof(global::app.type.item.time.@this)]);
    [LlmBuilder] public global::app.data.@this<global::app.type.item.duration.@this> Offset(global::app.actor.context.@this context)
        => global::app.data.@this<global::app.type.item.duration.@this>.From(context.Ok(Value.Offset));

    /// <summary>Bare ISO round-trip form — the serializer renders this.</summary>
    public override string ToString() =>
        Value.ToString("o", System.Globalization.CultureInfo.InvariantCulture);

    // ---- Comparison — the value's own behavior (see app.data.Comparison) ----

    /// <summary>Date family outranks text — ISO text coerces into the datetime.</summary>
    public override int Rank => 550;

    /// <summary>Instant ordering in caller order; the other side coerces into datetime through
    /// the pure <c>Create</c> core (ISO text → datetime). Non-coercible → Incomparable.</summary>
    protected override System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(global::app.type.item.@this other, global::app.actor.context.@this context)
    {
        var b = other as @this ?? Create(other, Type);
        if (b is null) return new(global::app.data.Comparison.Incomparable);
        var c = Value.ToUniversalTime().CompareTo(b.Value.ToUniversalTime());
        return new(c < 0 ? global::app.data.Comparison.Less
                 : c > 0 ? global::app.data.Comparison.Greater
                 : global::app.data.Comparison.Equal);
    }

    // ---- Equality + order (by instant) ----
    public bool AreEqual(object? other) => other switch
    {
        @this d => Value.ToUniversalTime() == d.Value.ToUniversalTime(),
        System.DateTimeOffset dto => Value.ToUniversalTime() == dto.ToUniversalTime(),
        System.DateTime dt => Value.ToUniversalTime() == new System.DateTimeOffset(dt).ToUniversalTime(),
        _ => false,
    };

    public bool Equals(@this? other) => other is not null && AreEqual(other);
    public override bool Equals(object? obj) => Equals(obj as @this);
    // the hash .NET gives a text, over the instant: it has a key, so a sender can't choose many with one hash
    public override int GetHashCode() => string.GetHashCode(
        System.Runtime.InteropServices.MemoryMarshal.Cast<long, char>([Value.UtcTicks]), System.StringComparison.Ordinal);
}
