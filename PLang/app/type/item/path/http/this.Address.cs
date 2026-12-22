namespace app.type.item.path.http;

// An http path made from a written url: the url a request goes to, and how a relative one joins its base.
public sealed partial class @this : global::app.type.item.ICreate<@this>
{
    /// <summary>An http path passes through; anything else is declined, for the courier to make.</summary>
    public static new @this? Create(object? value) => value as @this;

    /// <summary>A written url made an http path: absolute (http or https), or a bare host — <c>https://</c> is
    /// assumed. A relative url (a leading <c>/</c>) needs a base to join (<see cref="Address"/>): alone it is
    /// NoBaseUrl; any other scheme is InvalidUrlScheme, and one that is no URL (an IPv6 address with a scope) InvalidUrl.</summary>
    public static new @this? Create(object? value, global::app.type.@this? type, global::app.data.@this data)
    {
        if (value is @this self) return self;
        if (value is null or global::app.type.item.@null.@this) return null;
        var text = (value as global::app.type.item.@this)?.ToString() ?? value as string;
        if (text == null) return null;
        if (text.StartsWith('/'))
        {
            data.Fail(new global::app.error.@this(
                $"'{text}' is a relative url — it needs a base url to join. Use 'configure http, base url https://...'",
                "NoBaseUrl", 400));
            return null;
        }
        var url = text.Contains("://") ? text : "https://" + text;
        if (!System.Uri.TryCreate(url, System.UriKind.Absolute, out var uri) || (uri.Scheme != "http" && uri.Scheme != "https"))
        {
            data.Fail(new global::app.error.@this($"Only http:// and https:// URLs are allowed, got '{text}'", "InvalidUrlScheme", 400));
            return null;
        }
        try { return new @this(url, Typed(url, data.Context)); }
        catch (System.ArgumentException ex)
        {
            data.Fail(new global::app.error.@this($"'{text}' is no URL", "InvalidUrl", 400)
                { list = [global::app.error.@this.FromException(ex)] });
            return null;
        }
    }

    /// <summary>The url <paramref name="url"/> names, with this as its base: a relative one (a leading <c>/</c>) is
    /// joined onto this; any other is an http url of its own.</summary>
    public global::app.data.@this<@this> Address(global::app.type.item.text.@this url, actor.context.@this context)
    {
        var text = url.ToString();
        if (text.StartsWith('/')) return context.Ok<@this>((@this)Combine(text));
        var carrier = new global::app.data.@this<@this>("url", context: context);
        return Create(text, carrier.Type, carrier) is { } path ? context.Ok<@this>(path) : carrier;
    }
}
