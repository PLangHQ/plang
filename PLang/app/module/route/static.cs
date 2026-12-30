namespace app.module.route;

/// <summary>
/// <c>add static route "/robots.txt", "/css/**"</c> — addresses the web server answers with the app's files as they are.
/// <c>*</c> stops at the folder, <c>**</c> takes the folders under it.
/// </summary>
[Action("static", Cacheable = false)]
public partial class Static : IContext
{
    /// <summary>The addresses, each as the step writes it: a <c>%name%</c> in one is the request's, as in
    /// <c>add route</c>.</summary>
    [IsNotNull]
    public partial data.@this<global::app.type.item.list.@this<type.address.@this>> Path { get; init; }

    /// <summary>How long a browser keeps a file without asking again. Left out, it asks each time whether the file
    /// changed.</summary>
    public partial data.@this<global::app.type.item.duration.@this>? Cache { get; init; }

    /// <summary>The server the route is added to. Left out, the one that called the goal.</summary>
    public partial data.@this<global::app.module.webserver.type.webserver.@this>? Webserver { get; init; }

    public Task<data.@this> Start()
        => Task.FromResult(Context.Error(
            new global::app.error.ActionError("route.static isn't built yet", "NotBuiltYet", 501)));
}
