namespace app.module.webserver.type.origin.website;

/// <summary>
/// A website, as a browser tells one from another: by its scheme, its host and its port (<c>https://app.plang.is</c>).
/// However it is written, it is held as a browser writes it: in small letters, with no port that goes without saying.
/// </summary>
internal sealed record @this
{
    private readonly string _text;

    /// <summary>The website <paramref name="text"/> writes; one that is no website's whole address is refused,
    /// thrown.</summary>
    internal @this(string text)
    {
        if (!System.Uri.TryCreate(text, System.UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http")
            || uri.UserInfo.Length > 0 || uri.PathAndQuery != "/" || uri.Fragment.Length > 0
            || System.Uri.CheckHostName(uri.IdnHost) == System.UriHostNameType.Unknown)
            throw new global::app.error.AppException(new global::app.error.@this(
                $"'{text}' is no website: write its whole address and nothing after it, as https://app.plang.is"
                + (text.Trim() == "*" ? ". A page anybody's website may read says so itself, with `set response header`" : ""), "OriginRefused", 400));
        Scheme = uri.Scheme;
        _text = $"{uri.Scheme}://{(uri.HostNameType == System.UriHostNameType.IPv6 ? uri.Host : uri.IdnHost)}{(uri.IsDefaultPort ? "" : ":" + uri.Port)}";
    }

    /// <summary><c>https</c>, or <c>http</c>.</summary>
    internal string Scheme { get; }

    public override string ToString() => _text;
}
