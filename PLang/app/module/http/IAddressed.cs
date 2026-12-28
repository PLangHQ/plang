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
    /// one with no base is NoBaseUrl, another scheme InvalidUrlScheme. Beside it, the url as it shows when it holds a
    /// secret (<c>https://api.example/x?key=****</c>), for what is kept or said of the request; null for any other.
    /// The Url is read once, so both are of the same one. A value in it with a secret inside stops.</summary>
    async System.Threading.Tasks.Task<(data.@this<global::app.type.item.path.http.@this> url, string? shown)> Target()
    {
        var (settled, view) = await global::app.View.Send.Judge(Url, Context);
        // a url that can't be read, or holds nothing, is the slot's own error
        if (!settled.Success || settled.Peek().IsNull || await settled.Peek().Open(Context) != null
            || await view.Text(settled, Context) is not { } sent)
            return (data.@this<global::app.type.item.path.http.@this>.From(await Url.Use(Joined)), null);
        var target = await Joined((global::app.type.item.text.@this)sent);
        var shown = await global::app.View.Out.Text(settled, Context);
        if (shown == sent) return (data.@this<global::app.type.item.path.http.@this>.From(target), null);
        // why it is no url to go to quotes the url, which holds the secret: said of what it shows
        if (target.Error is { } error)
            target = Context.Error(new global::app.error.@this($"'{shown}' is no url a request can go to", error.Key, error.Status));
        return (data.@this<global::app.type.item.path.http.@this>.From(target), shown);
    }

    /// <summary>What the build expects the answer to be, for the step that keeps it: what the extension of a literal url
    /// says. Nothing for a url that holds a variable, an extension no type has, and one whose type is plang's own machinery
    /// (<c>.plang</c>: a whole Data, whose value's type only the answer tells).</summary>
    async System.Threading.Tasks.Task<data.@this> Expect() => Url.HasVariable || BaseUrl?.HasVariable == true ? Context.Ok()
        : await (await Target()).url.Use(url =>
        {
            var type = url.Kind(Context);
            return System.Threading.Tasks.Task.FromResult(type.IsNull || type.Internal ? Context.Ok() : Context.Ok(type));
        });

    // the url joined onto BaseUrl; a base that holds nothing (the slot unset) is no base
    private async System.Threading.Tasks.Task<data.@this> Joined(global::app.type.item.text.@this url)
    {
        if (BaseUrl is { IsInitialized: true })
            return await BaseUrl.Use(@base => System.Threading.Tasks.Task.FromResult<data.@this>(@base.Address(url, Context)));
        var carrier = new data.@this<global::app.type.item.path.http.@this>("url", context: Context);
        return global::app.type.item.path.http.@this.Create(url, carrier.Type, carrier) is { } path ? Context.Ok<global::app.type.item.path.http.@this>(path) : carrier;
    }
}
