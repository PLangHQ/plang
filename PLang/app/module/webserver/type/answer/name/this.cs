namespace app.module.webserver.type.answer.name;

/// <summary>
/// The name of something in an answer's head, a header's or a cookie's: letters, digits and a few signs of plain ascii. Any
/// other character could end the name, or its line, and what follows would be a header of whoever wrote it.
/// </summary>
internal readonly record struct @this(string Text)
{
    /// <summary>Whether it can be sent as a name.</summary>
    internal bool IsAllowed => Text.Length > 0 && Text.All(c => char.IsAsciiLetterOrDigit(c) || "!#$%&'*+-.^_`|~".Contains(c));
}
