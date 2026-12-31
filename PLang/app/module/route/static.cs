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

    public async Task<data.@this> Start()
    {
        // a time that can't be read stops the step: a browser would be told another than the one written
        var cache = Cache == null ? null : await Cache.Value();
        return await Path.Use(async paths =>
        {
            var types = Context.App.type.list;
            var segment = new List<type.address.segment.list.@this>();
            foreach (var path in paths.Items(Context))
            {
                var read = await path.Use<type.address.@this>(async written => await (await written.Named(Context)).Use(address =>
                {
                    segment.Add(address.Segment(types));
                    return Task.FromResult(Context.Ok());
                }));
                if (!read.Success || read.Exits) return read;
            }
            // all of them, or none when one is no address
            return await global::app.module.webserver.type.webserver.@this.Of(Context).Use(Webserver, Context, webserver =>
            {
                foreach (var each in segment) webserver.Add(new global::app.module.webserver.type.route.@static.@this(webserver, each, cache), Context);
                return Task.FromResult(Context.Ok());
            });
        });
    }
}
