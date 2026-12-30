namespace app.module.webserver.type.webserver.list;

/// <summary>The web servers an app has running. A step names one by the variable that holds it or by its host; the goals a
/// server runs mean that one when they name none. They end with the app.</summary>
public sealed class @this : global::app.type.item.list.structure<webserver.@this>, System.IAsyncDisposable
{
    private readonly object _gate = new();

    /// <summary>The servers of <paramref name="app"/>, none yet.</summary>
    public @this(global::app.@this app) : base(app.type.list[typeof(@this)]) => app.KeepAlive.Add(this);

    /// <summary>Holds <paramref name="webserver"/>, now running.</summary>
    internal void Hold(webserver.@this webserver) { lock (_gate) Add(webserver); }

    /// <summary>Lets <paramref name="webserver"/> go, no longer running.</summary>
    internal void Release(webserver.@this webserver)
    {
        lock (_gate)
            if (Items().ToList().IndexOf(webserver) is var at and >= 0) RemoveAt(at);
    }

    /// <summary>The one <paramref name="host"/> names, for <paramref name="asker"/>: null when none does, refused when
    /// several do.</summary>
    internal global::app.data.@this<webserver.@this>? Find(string host, global::app.actor.context.@this asker)
    {
        var named = Items().Where(webserver => webserver.IsNamed(host)).ToList();
        return named.Count switch
        {
            0 => null,
            1 => asker.Ok(named[0]),
            _ => asker.Error<webserver.@this>(new global::app.error.@this(
                $"{named.Count} web servers answer for {host}: name one with its port, {host}:{named[0].Port}", "WebserverAmbiguous", 400)),
        };
    }

    /// <summary>The server a step means, handed to <paramref name="then"/>: the one it names
    /// (<paramref name="named"/>), else the one <paramref name="asker"/> is a goal of. With neither it is refused, also when
    /// one runs: none is picked.</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this> Use(global::app.data.@this<webserver.@this>? named,
        global::app.actor.context.@this asker, System.Func<webserver.@this, System.Threading.Tasks.Task<global::app.data.@this>> then)
    {
        if (named != null && await named.Given() is not null) return await named.Use(Running);
        return webserver.@this.Here(asker) is { } here ? await Running(here)
            : asker.Error(new global::app.error.@this(
                "no web server called this goal, and the step names none: say which one it is for, as `to %server%`", "WebserverNotNamed", 400));

        System.Threading.Tasks.Task<global::app.data.@this> Running(webserver.@this webserver)
            => webserver.HasEnded
                ? System.Threading.Tasks.Task.FromResult(asker.Error(new global::app.error.@this($"the web server {webserver} has stopped", "WebserverStopped", 409)))
                : then(webserver);
    }

    /// <summary>The app is going: each server still running ends now, and what it runs is cut.</summary>
    public async System.Threading.Tasks.ValueTask DisposeAsync()
    {
        foreach (var webserver in Items().ToList()) await webserver.DisposeAsync();
    }
}
