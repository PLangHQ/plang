namespace app.module.http;

/// <summary>An http action that goes to a url — request, download, upload: its written <c>Url</c>, and the
/// <c>BaseUrl</c> a relative one joins.</summary>
public interface IAddressed
{
    data.@this<global::app.type.item.text.@this> Url { get; }
    data.@this<global::app.type.item.path.http.@this>? BaseUrl { get; }
    actor.context.@this Context { get; }

    /// <summary>The url the action goes to — what the build expects and what the run requests, one answer: a
    /// relative Url joined onto BaseUrl, any other an http url of its own (a bare host is https); a relative
    /// one with no base is NoBaseUrl, another scheme InvalidUrlScheme.</summary>
    async System.Threading.Tasks.Task<data.@this<global::app.type.item.path.http.@this>> Target()
    {
        if (await Shown() is not { } shown)
            return data.@this<global::app.type.item.path.http.@this>.From(await Url.Use(Joined));
        var sent = await global::app.View.Send.Text(await Url.Settle(), Context);
        var target = await Joined((global::app.type.item.text.@this)sent!);
        // why it is no url to go to quotes the url, which holds the secret: said of what it shows
        if (target.Error is { } error)
            target = Context.Error(new global::app.error.@this($"'{shown}' is no url a request can go to", error.Key, error.Status));
        return data.@this<global::app.type.item.path.http.@this>.From(target);
    }

    /// <summary>The url as it shows, when it holds a secret (<c>https://api.example/x?key=****</c>), for what is kept or
    /// said of the request; null for any other. One that holds a value with a secret inside stops.</summary>
    async System.Threading.Tasks.Task<string?> Shown()
    {
        await global::app.View.Send.Judge(Url, Context);
        var settled = await Url.Settle();
        // a url that can't be read is Target's error
        if (!settled.Success || await settled.Peek().Open(Context) != null) return null;
        var shown = await global::app.View.Out.Text(settled, Context);
        return shown == await global::app.View.Send.Text(settled, Context) ? null : shown;
    }

    // the url joined onto BaseUrl; a base that holds nothing (the slot unset) is no base
    private async System.Threading.Tasks.Task<data.@this> Joined(global::app.type.item.text.@this url)
    {
        if (BaseUrl is { IsInitialized: true })
            return await BaseUrl.Use(@base => System.Threading.Tasks.Task.FromResult<data.@this>(@base.Address(url, Context)));
        var carrier = new data.@this<global::app.type.item.path.http.@this>("url", context: Context);
        return global::app.type.item.path.http.@this.Create(url, carrier.Type, carrier) is { } path ? Context.Ok<global::app.type.item.path.http.@this>(path) : carrier;
    }
}
