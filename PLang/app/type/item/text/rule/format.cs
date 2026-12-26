namespace app.type.item.text.rule;

/// <summary>What a text says (<c>date-time</c>, <c>image/gif</c>). The field's type makes the value and refuses what is
/// none, so there is nothing more to check; a problem with it is this rule's.</summary>
internal class format : @this
{
    internal override string Word => "format";
    protected override string Must => "";
    protected override bool Fits(string text) => true;
}

/// <summary>A text that is an email address. It stays a text.</summary>
internal sealed class email : format
{
    protected override string Must => "must be an email address, like jon@example.com";

    // an address may be written with a name around it (`Jon <jon@example.com>`), which is more than the address
    protected override bool Fits(string text)
        => System.Net.Mail.MailAddress.TryCreate(text, out var address) && address.Address == text;
}

/// <summary>A text that is a whole uri. It stays a text: a url value would fetch its page when it is written.</summary>
internal sealed class uri : format
{
    protected override string Must => "must be a uri, like https://example.com/page";

    // its scheme asked by itself: .NET takes a path (`/etc/x`) as a whole uri too
    protected override bool Fits(string text)
        => text.IndexOf(':') is var at and > 0 && System.Uri.CheckSchemeName(text[..at])
           && System.Uri.IsWellFormedUriString(text, System.UriKind.Absolute);
}
