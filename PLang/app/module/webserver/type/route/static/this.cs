namespace app.module.webserver.type.route.@static;

/// <summary>
/// A route the app's files answer: the file at the request's path, under the app's folder, as it is. A path that is no
/// file there, one that is never sent, and one the app may not read are the same to who asks: no such address. The
/// <c>error</c> channel has why it couldn't be read.
/// </summary>
internal sealed class @this : route.@this
{
    /// <summary>A step adds one with <c>add static route</c>: none names it as a type.</summary>
    public static new bool Internal => true;

    private readonly global::app.type.item.duration.@this? _cache;

    // the route says /.well-known itself, whose files are for whoever asks
    private readonly bool _isWellKnown;

    /// <summary>The files at the address, which <paramref name="webserver"/> sends and a browser keeps for
    /// <paramref name="cache"/> without asking again; null when it asks each time whether one changed. Whoever asks may have
    /// them: a read is signed by nobody.</summary>
    internal @this(webserver.@this webserver, global::app.module.route.type.address.segment.list.@this segment, global::app.type.item.duration.@this? cache)
        : base(webserver, segment, new(global::app.module.http.HttpMethod.GET, webserver.Types[typeof(global::app.type.item.choice.@this<global::app.module.http.HttpMethod>)]),
            new(true, webserver.Types[typeof(global::app.type.item.@bool.@this)]), null, null)
        => (_cache, _isWellKnown) = (cache, segment.Begins(file.@this.WellKnown));

    /// <summary>Sends the file. An event a step bound to its address runs as for any request, in an app of the request's
    /// own; with none, no app is made.</summary>
    internal override async System.Threading.Tasks.Task Start(request.@this request, IReadOnlyList<global::app.data.@this> given)
    {
        if (await request.IsNamed()) await request.Run(given, _ => Send(request, "private, "));
        else await request.Run(() => Send(request, ""));
    }

    // The file, as `scope` says who may keep it; the app's own user asks for it, whoever the visitor is.
    private async System.Threading.Tasks.Task<global::app.data.@this> Send(request.@this request, string scope)
    {
        var context = request.Setup.App.actor.list.User.Context;
        var cache = scope + (_cache == null ? "no-cache"
            : $"max-age={(long)System.Math.Clamp(_cache.Value.TotalSeconds, 0, int.MaxValue)}");
        var file = new file.@this(request.Webserver, request.Path!, request.Message, context, cache, _isWellKnown);
        var found = await file.Found();
        if (found.Success) return await request.Send(file, context);
        // one that isn't there is nobody's trouble
        if (found.Error is not { Key: "NotFound" }) await context.Actor.Channel.Report(found);
        return await request.Absent(context);
    }
}
