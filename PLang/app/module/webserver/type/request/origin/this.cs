using Website = app.module.webserver.type.origin.website.@this;

namespace app.module.webserver.type.request.origin;

/// <summary>
/// The website whose page sent a request, as the browser says it (<c>Origin</c>), judged once: the server's own, one the app
/// named (<c>%!webserver.setting.origin%</c>), or another. A request no page of a website sent, and one the browser says
/// nothing of, is of none.
/// </summary>
internal sealed class @this
{
    private readonly Website? _website;

    /// <summary>The website <paramref name="request"/> was sent from, <paramref name="named"/> those the app named.</summary>
    internal @this(request.@this request, type.origin.@this named)
    {
        var said = request.Message.Header["Origin"].ToList();
        if (said.Count == 0) return;
        _website = said is [var one] ? Read(one) : null;
        if (_website != null && IsItself(_website)) return;
        IsNamed = _website != null && named.Has(_website);
        IsAnother = !IsNamed;

        // Whether it is the server's own: the name and the port the visitor asked for, and who asks for another server's is
        // answered nothing. A server that answers https has no page over http, and one that doesn't can't tell what a proxy
        // before it takes. A named proxy may ask by another name than the visitor did.
        bool IsItself(Website website)
            => (website.Scheme == "https" || !request.Webserver.IsSecure)
               && (request.Message.Header["Host"].FirstOrDefault() is { } asked && website.Equals(Read($"{website.Scheme}://{asked}"))
                   || request.IsProxied && website.Equals(Read($"https://{request.Webserver.Name}")));

        Website? Read(string text)
        {
            try { return new(text); }
            catch (global::app.error.AppException) { return null; }
        }
    }

    /// <summary>Whether the app named it: its pages may do here what the server's own may.</summary>
    internal bool IsNamed { get; }

    /// <summary>Whether it is another's: its pages may ask, and neither send anything nor read what is answered.</summary>
    internal bool IsAnother { get; }

    /// <summary>The website; <c>null</c> when the browser won't say which it is, as it writes that.</summary>
    public override string ToString() => _website?.ToString() ?? "null";
}
