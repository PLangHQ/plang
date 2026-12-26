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
        _regex = new Regex(End(written), RegexOptions.NonBacktracking | RegexOptions.CultureInvariant);
    }

    internal override string Word => "pattern";
    protected override string Must => $"must match {_written}";
    protected override bool Fits(string text) => _regex.IsMatch(text);

    // In a schema `$` is the end of the text; in .NET it is also before a line break at the end, which would let one more
    // character through.
    private string End(string written)
    {
        var expression = new System.Text.StringBuilder();
        var isSet = false;
        for (var at = 0; at < written.Length; at++)
        {
            var letter = written[at];
            if (letter == '\\' && at + 1 < written.Length) { expression.Append(letter).Append(written[++at]); continue; }
            if (letter == '[') isSet = true;
            else if (letter == ']') isSet = false;
            if (letter == '$' && !isSet) expression.Append(@"\z");
            else expression.Append(letter);
        }
        return expression.ToString();
    }
}
