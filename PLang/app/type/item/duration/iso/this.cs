namespace app.type.item.duration.iso;

/// <summary>A span in ISO 8601 — <c>PT30S</c>, <c>P1DT2H30M</c>. Years and months are refused: a span has no
/// calendar.</summary>
public sealed class @this : duration.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>A span born holding <paramref name="type"/>, the app's <c>{duration, iso}</c>.</summary>
    public @this(System.TimeSpan value, global::app.type.@this type) : base(value, type) { }

    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        writer.String(System.Xml.XmlConvert.ToString(Value));
        return default;
    }

    /// <summary>A span, or a text in ISO 8601, as an iso duration born holding <paramref name="type"/>; a text in
    /// another form is refused, naming how iso is written.</summary>
    public static new @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        if (type is not null && Measure(raw, Read) is { } value) return new(value, type);
        Refuse(raw, "iso", "PT30S", data);
        return null;
    }

    /// <summary>The span a text in ISO 8601 spells (<c>PT30S</c>, <c>-P1DT2H</c>); null for any other text: years and
    /// months, a text ending in its <c>P</c> or <c>T</c>, a unit written twice.</summary>
    internal static System.TimeSpan? Read(string s)
    {
        bool negative = s.StartsWith('-');
        if (negative) s = s[1..];
        if (s.Length < 2 || s[0] != 'P' || s[^1] == 'T') return null;
        s = s[1..];
        double days = 0, hours = 0, minutes = 0, seconds = 0;
        bool inTime = false;
        var units = "";
        int i = 0;
        while (i < s.Length)
        {
            if (s[i] == 'T')
            {
                if (inTime) return null;
                inTime = true; i++; continue;
            }
            int start = i;
            while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++;
            if (i == start || i >= s.Length) return null;
            if (!double.TryParse(s[start..i], System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture, out var n)) return null;
            if (units.Contains(s[i])) return null;
            units += s[i];
            switch (s[i])
            {
                case 'Y':
                case 'M' when !inTime:
                    return null; // calendar units unsupported
                case 'W': days += n * 7; break;
                case 'D': days += n; break;
                case 'H' when inTime: hours += n; break;
                case 'M' when inTime: minutes += n; break;
                case 'S' when inTime: seconds += n; break;
                default: return null;
            }
            i++;
        }
        // each unit's span, summed; a length longer than a span holds, one unit's or the sum's, is no span
        var span = System.TimeSpan.Zero;
        foreach (var ticks in (double[])[days * System.TimeSpan.TicksPerDay, hours * System.TimeSpan.TicksPerHour,
                     minutes * System.TimeSpan.TicksPerMinute, seconds * System.TimeSpan.TicksPerSecond])
        {
            if (ticks >= System.TimeSpan.MaxValue.Ticks) return null;
            var part = System.TimeSpan.FromTicks((long)ticks);
            if (part > System.TimeSpan.MaxValue - span) return null;
            span += part;
        }
        return negative ? -span : span;
    }
}
