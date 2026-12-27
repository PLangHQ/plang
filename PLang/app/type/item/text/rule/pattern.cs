using System.Text.RegularExpressions;

namespace app.type.item.text.rule;

/// <summary>A text has a part that matches a regular expression. It runs without backtracking, so no text that is sent can
/// make it stall; an expression that needs it (a lookahead) throws here, where the schema is read.</summary>
internal sealed class pattern : @this
{
    private readonly string _written;
    private readonly Regex _regex;

    /// <summary>The rule for the expression <paramref name="written"/>.</summary>
    internal pattern(string written)
    {
        _written = written;
        _regex = new Regex(Narrow(written), RegexOptions.NonBacktracking | RegexOptions.CultureInvariant);
    }

    internal override string Word => "pattern";
    protected override string Must => $"must match {_written}";
    protected override bool Fits(string text) => _regex.IsMatch(text);

    // What a schema means by `\d`, `\w`, `.` and `$`, where .NET takes more: digits and letters of every script, a `\r`, and
    // a line break after the end. In a set, what isn't a digit or a letter is written as the ranges around them.
    private string Narrow(string written)
    {
        var expression = new System.Text.StringBuilder();
        var isSet = false;
        for (var at = 0; at < written.Length; at++)
        {
            var letter = written[at];
            if (letter == '\\' && at + 1 < written.Length)
            {
                expression.Append(written[++at] switch
                {
                    'd' => isSet ? "0-9" : "[0-9]",
                    'w' => isSet ? "a-zA-Z0-9_" : "[a-zA-Z0-9_]",
                    'D' => isSet ? @"\x00-/:-\uFFFF" : "[^0-9]",
                    'W' => isSet ? @"\x00-/:-@\[-\^`{-\uFFFF" : "[^a-zA-Z0-9_]",
                    var escaped => $"\\{escaped}",
                });
                continue;
            }
            if (letter == '[') isSet = true;
            else if (letter == ']') isSet = false;
            expression.Append(isSet ? letter.ToString() : letter switch
            {
                '$' => @"\z",
                '.' => @"[^\n\r\u2028\u2029]",
                _ => letter.ToString(),
            });
        }
        return expression.ToString();
    }
}
