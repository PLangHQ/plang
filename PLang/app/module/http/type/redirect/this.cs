using Data = global::app.data.@this;

namespace app.module.http.type.redirect;

/// <summary>
/// PLang <c>redirect</c> value — how a request follows redirects: <c>{follow: true, max: 10}</c>. Each member left
/// out keeps its default, which lives here once: a request that says nothing about redirects follows up to ten.
/// The http module's own, as crypto's <c>hash</c> lives under crypto.
/// </summary>
[global::app.Attributes.PlangType("redirect")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>, global::app.type.item.IDefault<@this>
{
    public static string Shape => "object";

    /// <summary>Whether the request follows a redirect — <c>%!http.request.setting.redirect.follow%</c>.</summary>
    [Out, Store] public global::app.type.item.@bool.@this Follow { get; }

    /// <summary>How many redirects it follows at most — <c>%!http.request.setting.redirect.max%</c>.</summary>
    [Out, Store] public global::app.type.item.number.@this Max { get; }

    /// <summary>The defaults: follow, up to ten.</summary>
    public @this() : this(true, 10) { }

    /// <summary>A request that says nothing of redirects follows up to ten.</summary>
    public static @this Default => new();

    private @this(global::app.type.item.@bool.@this follow, global::app.type.item.number.@this max)
    {
        Follow = follow;
        Max = max;
    }

    public override bool IsLeaf => false;

    /// <summary>The address <paramref name="response"/> sends <paramref name="request"/> on to, as .NET's own client
    /// takes it: a relative one is the request's server's, a fragment carries over, https never goes on to http,
    /// and an address that is neither is none to follow. Null when the response is the answer.</summary>
    internal System.Uri? Next(System.Net.Http.HttpRequestMessage request, System.Net.Http.HttpResponseMessage response)
    {
        if (!Follow.Value || (int)response.StatusCode is not (300 or 301 or 302 or 303 or 307 or 308)
            || response.Headers.Location is not { } location) return null;
        var address = request.RequestUri!;
        if (!location.IsAbsoluteUri) location = new System.Uri(address, location);
        if (address.Fragment.Length > 0 && location.Fragment.Length == 0)
            location = new System.UriBuilder(location) { Fragment = address.Fragment }.Uri;
        return location.Scheme == System.Uri.UriSchemeHttps
            || location.Scheme == System.Uri.UriSchemeHttp && address.Scheme == System.Uri.UriSchemeHttp ? location : null;
    }

    /// <summary>The method a request of <paramref name="method"/> goes on with after <paramref name="status"/>: a POST
    /// that moved, and any but a HEAD told to see another address, becomes a GET, which sends no body; any other stays.</summary>
    internal System.Net.Http.HttpMethod Method(System.Net.Http.HttpMethod method, System.Net.HttpStatusCode status)
        => (int)status switch
        {
            300 or 301 or 302 when method == System.Net.Http.HttpMethod.Post => System.Net.Http.HttpMethod.Get,
            303 when method != System.Net.Http.HttpMethod.Head => System.Net.Http.HttpMethod.Get,
            _ => method,
        };

    /// <summary>A redirect is made from a dict of its members — any left out keeps its default; a member that is
    /// no member of a redirect, or a value it can't take, declines with why.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, Data data)
    {
        if (raw is @this redirect) return redirect;
        if (raw is not global::app.type.item.dict.@this dict)
        {
            data.Fail(new global::app.error.@this("a redirect is {follow, max}", "RedirectInvalid", 400));
            return null;
        }
        var @default = new @this();
        global::app.type.item.@bool.@this follow = @default.Follow;
        global::app.type.item.number.@this max = @default.Max;
        foreach (var entry in dict.Entries(data.Context!))
            switch (entry.Name.ToLowerInvariant())
            {
                case "follow" when entry.Peek() is global::app.type.item.@bool.@this f: follow = f; break;
                case "max" when entry.Peek() is global::app.type.item.number.@this m: max = m; break;
                default:
                    data.Fail(new global::app.error.@this(
                        $"a redirect's members are follow (true or false) and max (a number) — not {entry.Name}", "RedirectInvalid", 400));
                    return null;
            }
        return new @this(follow, max);
    }

    /// <summary>Writes itself as its dict.</summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        writer.BeginObject();
        writer.Name("follow"); writer.Bool(Follow.Value);
        writer.Name("max"); await Max.Output(writer);
        writer.EndObject();
    }

    public override bool Equals(object? obj) => obj is @this other && Follow.Value == other.Follow.Value && Max.Equals(other.Max);
    public override int GetHashCode() => System.HashCode.Combine(Follow.Value, Max.GetHashCode());
}
