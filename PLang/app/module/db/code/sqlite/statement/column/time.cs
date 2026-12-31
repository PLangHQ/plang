using System.Globalization;

namespace app.module.db.code.sqlite.statement.column;

/// <summary>A column declared to hold a time of day.</summary>
internal sealed class time(string name) : written(name, "time")
{
    private readonly string[] _format = ["HH:mm:ss.FFFFFFF", "HH:mm"];

    private protected override object? Parse(ReadOnlySpan<char> text)
        => TimeOnly.TryParseExact(text, _format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time) ? time : null;
}
