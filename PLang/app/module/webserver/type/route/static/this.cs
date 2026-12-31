using Disk = global::app.type.item.path.file.@this;
using Place = global::app.type.item.path.file.place.@this;
using Verb = global::app.type.item.path.verb;

namespace app.module.webserver.type.route.@static;

/// <summary>
/// A route the app's files answer: the file at the request's path, under the app's folder, as it is. A path that is no
/// file there, one that is never sent, and one the app may not read are the same to who asks: no such address. The
/// <c>error</c> channel has why it couldn't be read.
/// </summary>
internal sealed class @this : route.@this
{
    private const string WellKnown = ".well-known";

    private readonly global::app.type.item.duration.@this? _cache;

    // the route says /.well-known itself, whose files are for whoever asks
    private readonly bool _isWellKnown;

    /// <summary>The files at the address, which a browser keeps for <paramref name="cache"/> without asking again; null when
    /// it asks each time whether one changed. Whoever asks may have them: a read is signed by nobody.</summary>
    internal @this(global::app.module.route.type.address.segment.list.@this segment, global::app.type.item.duration.@this? cache,
        global::app.type.list.@this types)
        : base(segment, new(global::app.module.http.HttpMethod.GET, types[typeof(global::app.type.item.choice.@this<global::app.module.http.HttpMethod>)]),
            new(true, types[typeof(global::app.type.item.@bool.@this)]), null, null)
        => (_cache, _isWellKnown) = (cache, segment.Begins(WellKnown));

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
        var context = request.Webserver.App.actor.list.User.Context;
        var path = (Disk)context.Filesystem.root.Combine(request.Path!.Text);
        var allowed = await Allowed(path, context);
        if (!allowed.Success || allowed.Exits)
        {
            await context.Actor.Channel.Report(allowed.Success
                ? context.Error(new global::app.error.PermissionDenied(path, Verb.read)) : allowed);
            return await request.Absent(context);
        }
        if (allowed.Peek() is not Place place || !IsSent(place, context)) return await request.Absent(context);
        // what it is comes before its bytes: one changed in between is sent with the tag it had, and asked for again
        var stat = await place.Stat(context);
        if (!stat.Success || await stat.Value() is not { IsFile: true } found) return await request.Absent(context);

        var cache = scope + (_cache == null ? "no-cache"
            : $"max-age={(long)System.Math.Clamp(_cache.Value.TotalSeconds, 0, int.MaxValue)}");
        return await request.Send(message => new(path, allowed, found, message, context, cache), context, isTimed: false);
    }

    // Whether the app may read what is at `path`: what the gate answers. One a link leads out of the app isn't asked about:
    // a visitor would have a person asked.
    private async System.Threading.Tasks.Task<global::app.data.@this> Allowed(Disk path, global::app.actor.context.@this context)
        => path.Location(context.Filesystem) is { } place && !place.IsUnder(context.Filesystem.root).Value
            ? context.Error(new global::app.error.PermissionDenied(place, Verb.read))
            : await path.Authorize(Verb.read, context);

    // Whether the file at `place`, where the disk opens it, is one that is sent: in the app's folder, no goal and no .pr of
    // one, and nothing on the way to it, nor itself, with a name that begins with a dot, but for /.well-known when the route
    // says it. A disk may take a name in any case, with dots, spaces and a stream after it, for the same file.
    private bool IsSent(Place place, global::app.actor.context.@this context)
    {
        var root = context.Filesystem.root;
        if (!place.IsUnder(root).Value) return false;
        for (global::app.type.item.path.@this at = place; at.Absolute.Length > root.Absolute.Length; at = at.Parent)
        {
            var name = at.Name.ToString();
            var isFirst = at.Parent.Absolute.Length <= root.Absolute.Length;
            if (name.StartsWith('.') && !(isFirst && _isWellKnown && string.Equals(name, WellKnown, System.StringComparison.OrdinalIgnoreCase))) return false;
            var plain = name.Split(':')[0].TrimEnd('.', ' ');
            if (plain.EndsWith(".goal", System.StringComparison.OrdinalIgnoreCase) || plain.EndsWith(".pr", System.StringComparison.OrdinalIgnoreCase)) return false;
        }
        return true;
    }
}
