using System.Globalization;

namespace app.module.db.code.sqlite.statement.column;

/// <summary>A column declared to hold a day.</summary>
internal sealed class date(string name) : written(name, "date")
{
    private protected override object? Parse(ReadOnlySpan<char> text)
        => DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : null;
}
