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
        => Task.FromResult(Context.Error(
            new global::app.error.ActionError("route.remove isn't built yet", "NotBuiltYet", 501)));
}
