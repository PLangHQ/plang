namespace app.module.route;

/// <summary><c>remove route "/summer" from %server%</c> — the address is a 404 from then on.</summary>
[Action("remove", Cacheable = false)]
public partial class Remove : IContext
{
    /// <summary>The address, as it was added.</summary>
    [IsNotNull]
    public partial data.@this<type.address.@this> Path { get; init; }

    /// <summary>The server the route is removed from. Left out, the one that called the goal.</summary>
    public partial data.@this<global::app.module.webserver.type.webserver.@this>? Webserver { get; init; }

    public Task<data.@this> Start()
        => global::app.module.webserver.type.webserver.@this.Of(Context).Use(Webserver, Context,
            webserver => Path.Use(async path => await (await path.Named(Context)).Use(address => Task.FromResult(
                webserver.Remove(address.Segment(Context.App.type.list), Context) ? Context.Ok()
                    : Context.Error(new global::app.error.@this($"{webserver} has no route {address}", "RouteNotFound", 404))))));
}
