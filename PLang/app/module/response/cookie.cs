namespace app.module.response;

/// <summary>
/// <c>set cookie "theme" to "dark", expires in 30 days</c> — a cookie the browser is given with the answer, said before
/// anything is written out. It comes back as <c>%!user.cookie.theme%</c>.
/// </summary>
[Action("cookie", Cacheable = false)]
public partial class Cookie : IContext
{
    /// <summary>The cookie's name.</summary>
    [IsNotNull]
    public partial data.@this<global::app.type.item.text.@this> Name { get; init; }

    /// <summary>What it holds.</summary>
    [IsNotNull]
    public partial data.@this Value { get; init; }

    /// <summary>How long the browser keeps it. Left out, until it is closed.</summary>
    public partial data.@this<global::app.type.item.duration.@this>? Expires { get; init; }

    /// <summary>Whether the browser sends it with a request that comes from another site's page: when a link is followed
    /// (lax), never (strict), always (none).</summary>
    [Default(type.cookie.Site.lax)]
    public partial data.@this<global::app.type.item.choice.@this<type.cookie.Site>> Site { get; init; }

    /// <summary>The page's own script may read it.</summary>
    [Default(false)]
    public partial data.@this<global::app.type.item.@bool.@this> Readable { get; init; }

    /// <summary>The browser sends it over http too, where the server answers https.</summary>
    [Default(false)]
    public partial data.@this<global::app.type.item.@bool.@this> Http { get; init; }

    public Task<data.@this> Start()
        => Site.Use(site => Readable.Use(readable => Http.Use(async http =>
        {
            var expires = Expires == null ? null : await Expires.Value();
            var cookie = new type.cookie.@this(await global::app.View.Send.Text(Name, Context) ?? "",
                await global::app.View.Send.Text(Value, Context) ?? "", expires?.Value, site.Value, readable.IsTruthy(), http.IsTruthy());
            if (cookie.Refused() is { } refused) return Context.Error(refused);
            return await global::app.module.webserver.type.request.@this.Use(Context,
                request => request.Head(null, [new("Set-Cookie", cookie.Header(request.Webserver.IsSecure))], Context));
        })));
}
