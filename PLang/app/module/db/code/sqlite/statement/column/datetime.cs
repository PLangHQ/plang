using System.Globalization;

namespace app.module.db.code.sqlite.statement.column;

/// <summary>A column declared to hold a moment. One written with no offset is in UTC, as SQLite's own are.</summary>
internal sealed class datetime(string name) : written(name, "datetime")
{
    // how others write one; SQLite's own way is read here, digit by digit, since .NET takes ten times as long over it
    private readonly string[] _format =
        ["yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK", "yyyy-MM-dd HH:mm:ss.FFFFFFFK", "yyyy-MM-dd HH:mm", "yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd"];

    private protected override object? Parse(ReadOnlySpan<char> text)
        => Plain(text) is { } moment ? moment
            : DateTimeOffset.TryParseExact(text, _format, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var other) ? other
            : null;

    // 2026-12-29 10:30:00, and up to seven digits of a second's fraction after it: as SQLite writes one, and plang.
    private static DateTimeOffset? Plain(ReadOnlySpan<char> text)
    {
        if (text.Length is < 19 or 20 or > 27 || text[4] != '-' || text[7] != '-' || text[10] != ' ' || text[13] != ':' || text[16] != ':'
            || text.Length > 19 && text[19] != '.') return null;
        int year = Number(text[..4]), month = Number(text[5..7]), day = Number(text[8..10]),
            hour = Number(text[11..13]), minute = Number(text[14..16]), second = Number(text[17..19]);
        if (year < 1 || month is < 1 or > 12 || day < 1 || day > DateTime.DaysInMonth(year, month)
            || hour is < 0 or > 23 || minute is < 0 or > 59 || second is < 0 or > 59) return null;

        var moment = new DateTimeOffset(year, month, day, hour, minute, second, TimeSpan.Zero);
        if (text.Length == 19) return moment;
        var ticks = Number(text[20..]);
        if (ticks < 0) return null;
        for (var digit = text.Length - 20; digit < 7; digit++) ticks *= 10;
        return moment.AddTicks(ticks);
    }

    // the whole number `digits` are; -1 when one of them is no digit
    private static int Number(ReadOnlySpan<char> digits)
    {
        var number = 0;
        foreach (var digit in digits)
        {
            if (!char.IsAsciiDigit(digit)) return -1;
            number = number * 10 + digit - '0';
        }
        return number;
    }
}
