namespace app.type.item.text.rule;

/// <summary>What a text says (<c>date-time</c>, <c>text/md</c>): the value is made of it here, and what makes none breaks
/// this rule.</summary>
internal class format : @this
{
    internal override string Word => "format";
    internal override bool Reads => true;
    protected override string Must => "";
    protected override bool Fits(string text) => true;

    // a format is said in a text; a value that is the type already was made of one
    internal override item.@this? From(item.@this sent, global::app.type.@this type, global::app.type.schema.make.@this make)
    {
        var made = sent is text.@this || sent.Type.Name == type.Name || type.Name == "text" ? make.Of(type, sent) : null;
        if (made == null) make.Tell(this, "must be " + global::app.type.schema.field.@this.Must(type));
        return made;
    }
}

/// <summary>A text that is an email address. It stays a text.</summary>
internal sealed class email : format
{
    protected override string Must => "must be an email address, like jon@example.com";

    // The longest an address may be, by the mail standard.
    private const int Longest = 254;

    // an address may be written with a name around it (`Jon <jon@example.com>`), which is more than the address
    protected override bool Fits(string text)
        => text.Length <= Longest && System.Net.Mail.MailAddress.TryCreate(text, out var address) && address.Address == text;
}

/// <summary>A text that is a whole uri. It stays a text: a url value would fetch its page when it is written.</summary>
internal sealed class uri : format
{
    protected override string Must => "must be a uri, like https://example.com/page";

    // its scheme asked by itself: .NET takes a path (`/etc/x`) as a whole uri too, and a line break at the end of one
    protected override bool Fits(string text)
        => !text.Any(letter => char.IsWhiteSpace(letter) || char.IsControl(letter)) && text.IndexOf(':') is var at and > 0 && System.Uri.CheckSchemeName(text[..at])
           && System.Uri.IsWellFormedUriString(text, System.UriKind.Absolute);
}
