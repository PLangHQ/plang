using System.Text.RegularExpressions;

namespace app.module.db.code.sqlite.sql;

/// <summary>
/// The SQL of a step as it is written, <paramref name="text"/>, for what SQLite doesn't say of it: which names stand in it,
/// which texts, and whether a list is written as one value. What is in a comment is no part of it.
/// </summary>
internal sealed class @this(string text)
{
    // a text, a name in quotes, a comment, a word (a value's with its @; any character past ASCII is one of a word), or one sign
    private const string Pattern = """
        (?<text>'(?:[^']|'')*')|(?<name>"(?:[^"]|"")*"|`(?:[^`]|``)*`|\[[^\]]*\])|--[^\n]*|/\*[\s\S]*?(?:\*/|$)|(?<word>@?[\w$\u0080-\uFFFF]+)|(?<sign>\S)
        """;

    private readonly Match[] _part = [.. Regex.Matches(text, Pattern, RegexOptions.ExplicitCapture | RegexOptions.CultureInvariant)
        .Where(part => part.Groups["text"].Success || part.Groups["name"].Success || part.Groups["word"].Success || part.Groups["sign"].Success)];

    /// <summary>Whether <paramref name="name"/> stands in it, as a word or in quotes.</summary>
    internal bool Has(string name) => _part.Any(part => !part.Groups["text"].Success
        && string.Equals(part.Groups["name"].Success ? part.Value[1..^1].Replace($"{part.Value[0]}{part.Value[0]}", $"{part.Value[0]}") : part.Value,
            name, StringComparison.OrdinalIgnoreCase));

    /// <summary>The value written alone in an <c>in (…)</c>, as <c>in (@ids)</c> is; null when none is.</summary>
    internal string? In
    {
        get
        {
            for (var i = 0; i + 3 < _part.Length; i++)
                if (Is(i, "in") && Is(i + 1, "(") && _part[i + 2].Value is ['@', _, ..] value && Is(i + 3, ")")) return value;
            return null;
        }
    }

    /// <summary>The word of a join that leaves out what it goes by, <c>using</c> or <c>natural</c>; null when every one says it,
    /// with <c>on</c>. A column may be named natural, and nothing using: that is SQL's own.</summary>
    internal string? Join
    {
        get
        {
            for (var i = 0; i + 1 < _part.Length; i++)
            {
                if (Is(i, "using") && Is(i + 1, "(")) return "using";
                if (!Is(i, "natural")) continue;
                var at = i + 1;
                while (at < _part.Length && _part[at].Value.ToLowerInvariant() is "left" or "right" or "full" or "inner" or "cross" or "outer") at++;
                if (at < _part.Length && Is(at, "join")) return "natural";
            }
            return null;
        }
    }

    /// <summary>The texts written in it, each as it reads, but for the ones a function of dates takes:
    /// <c>datetime('now')</c>.</summary>
    internal IEnumerable<string> Text
    {
        get
        {
            // whether each bracket that is open is a date function's
            var open = new Stack<bool>();
            for (var i = 0; i < _part.Length; i++)
            {
                if (Is(i, "(")) open.Push(i > 0 && _part[i - 1].Value.ToLowerInvariant()
                    is "date" or "time" or "datetime" or "julianday" or "unixepoch" or "strftime" or "timediff");
                else if (Is(i, ")")) open.TryPop(out _);
                else if (_part[i].Groups["text"].Success && !open.Contains(true)) yield return _part[i].Value[1..^1].Replace("''", "'");
            }
        }
    }

    private bool Is(int at, string part) => string.Equals(_part[at].Value, part, StringComparison.OrdinalIgnoreCase);
}
