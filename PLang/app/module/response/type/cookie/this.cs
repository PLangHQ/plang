namespace app.module.response.type.cookie;

/// <summary>
/// A cookie as an answer sends it. It is safe unless its step says otherwise: no script of the page reads it, another
/// site's request doesn't bring it, and a server that answers https has it sent over https alone.
/// </summary>
internal sealed class @this
{
    private readonly string _name;
    private readonly string _value;
    private readonly System.TimeSpan? _expires;
    private readonly Site _site;
    private readonly bool _isReadable;
    private readonly bool _isOpen;

    /// <summary>The cookie <paramref name="name"/> holding <paramref name="value"/>, kept for <paramref name="expires"/> or
    /// until the browser is closed, sent as <paramref name="site"/> says; a page's script reads it when it
    /// <paramref name="isReadable"/>, and it goes over http too when it <paramref name="isOpen"/>.</summary>
    internal @this(string name, string value, System.TimeSpan? expires, Site site, bool isReadable, bool isOpen)
        => (_name, _value, _expires, _site, _isReadable, _isOpen) = (name, value, expires, site, isReadable, isOpen);

    /// <summary>Why it can't be sent, null when it can: a name or a value with a line break in it would be a header of
    /// whoever wrote it. The value is never told: it may be a secret's.</summary>
    internal global::app.error.@this? Refused()
    {
        if (_name.Length == 0 || !_name.All(c => char.IsAsciiLetterOrDigit(c) || "!#$%&'*+-.^_`|~".Contains(c)))
            return new("a cookie's name is letters, digits and dashes, with no space and no line break in it", "CookieRefused", 400);
        return _value.Any(char.IsControl)
            ? new($"the cookie {_name} holds a line break or another control character", "CookieRefused", 400) : null;
    }

    /// <summary>It as a header's value, from a server that answers https when <paramref name="isSecure"/>. What a cookie's
    /// value can't hold is written as an address writes it, and read back from it.</summary>
    internal string Header(bool isSecure)
    {
        var header = $"{_name}={System.Uri.EscapeDataString(_value)}; Path=/";
        if (_expires is { } expires)
            header += "; Max-Age=" + ((long)System.Math.Max(0, expires.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (!_isReadable) header += "; HttpOnly";
        if (isSecure && !_isOpen) header += "; Secure";
        return header + "; SameSite=" + _site switch { Site.strict => "Strict", Site.none => "None", _ => "Lax" };
    }
}
