namespace app.module.route;

/// <summary>
/// <c>add route "/product/%id%(number)", call /product/Show</c> — an address the web server answers by running a goal.
/// The line says only what differs from the server's settings: its method, its size, its time.
/// </summary>
[Action("add", Cacheable = false)]
public partial class Add : IContext
{
    /// <summary>The address, as the step writes it. A <c>%name%</c> in it is a value the address holds, made at each
    /// request, with its type in parentheses after it: never a variable this step reads.</summary>
    [IsNotNull]
    public partial data.@this<type.address.@this> Path { get; init; }

    /// <summary>The goal call that answers a request to the address.</summary>
    [IsNotNull]
    public partial data.@this<global::app.goal.step.action.@this> Goal { get; init; }

    /// <summary>The method the address is asked by. Default: GET.</summary>
    [Default(global::app.module.http.HttpMethod.GET)]
    public partial data.@this<global::app.type.item.choice.@this<global::app.module.http.HttpMethod>> Method { get; init; }

    /// <summary>The most a request to the address may send. Left out, the server's setting.</summary>
    public partial data.@this<global::app.type.item.size.@this>? Size { get; init; }

    /// <summary>How long the goal may take for one request. Left out, the server's setting.</summary>
    public partial data.@this<global::app.type.item.duration.@this>? Timeout { get; init; }

    /// <summary>A request that isn't signed is taken too, for a sender that can't sign.</summary>
    [Default(false)]
    public partial data.@this<global::app.type.item.@bool.@this> Unsigned { get; init; }

    /// <summary>The server the route is added to. Left out, the one that called the goal.</summary>
    public partial data.@this<global::app.module.webserver.type.webserver.@this>? Webserver { get; init; }

    public Task<data.@this> Start()
        => Task.FromResult(Context.Error(
            new global::app.error.ActionError("route.add isn't built yet", "NotBuiltYet", 501)));
}
