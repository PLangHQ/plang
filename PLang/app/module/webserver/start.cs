namespace app.module.webserver;

/// <summary>
/// <c>start webserver, port 8080, on start call Configure</c> — a web server of the app's: the goal that sets it up runs
/// first, then the port opens. The answer is the running server.
/// </summary>
[Action("start", Cacheable = false)]
[global::app.Attributes.RequiresCapability("network")]
public partial class start : IContext
{
    /// <summary>The name the server answers for (<c>plang.is</c>). Left out, it answers this machine only.</summary>
    public partial data.@this<global::app.type.item.text.@this>? Host { get; init; }

    /// <summary>The port it listens on.</summary>
    public partial data.@this<global::app.type.item.number.@this>? Port { get; init; }

    /// <summary>The file of its https certificate, and of those between it and the one a browser trusts. Read again when it
    /// changes. Left out, it answers http.</summary>
    public partial data.@this<global::app.type.item.path.@this>? Certificate { get; init; }

    /// <summary>The file of the certificate's private key.</summary>
    public partial data.@this<global::app.type.item.path.@this>? Key { get; init; }

    /// <summary>The goal call that sets the server up (its routes, its events, its settings), run before the port opens;
    /// a failure of it is the step's, and the server doesn't start.</summary>
    public partial data.@this<global::app.goal.step.action.@this>? OnStart { get; init; }

    [Code]
    public partial global::app.module.webserver.code.IWebserver Webserver { get; }

    public async Task<data.@this<type.webserver.@this>> Start()
    {
        var host = Host == null ? null : await Host.Value();
        if (host != null && System.Uri.CheckHostName(host.ToString()) == System.UriHostNameType.Unknown)
            return Context.Error<type.webserver.@this>(new global::app.error.@this(
                $"'{host}' is no host: it is a name (plang.is) or an address of this machine, with no http:// and no port", "HostRefused", 400));
        var port = Port == null ? null : await Port.Value();
        if (port != null && new type.port.@this(port).Refused is { } refused) return Context.Error<type.webserver.@this>(refused);
        var certificate = Certificate == null ? null : await Certificate.Value();
        var key = Key == null ? null : await Key.Value();
        if (certificate == null && key != null)
            return Context.Error<type.webserver.@this>(new global::app.error.@this(
                "the key belongs to a certificate, and the step names none", "CertificateMissing", 400));
        if (certificate != null && key == null)
            return Context.Error<type.webserver.@this>(new global::app.error.@this(
                $"the certificate {certificate} answers https with its private key, and the step names none", "KeyMissing", 400));

        // the port opens once the goal has set the server up: one that runs on its own is waited for by nobody
        if (OnStart != null && await OnStart.Value() is { } setup && await setup.IsParallel(Context))
            return Context.Error<type.webserver.@this>(new global::app.error.@this(
                "the `on start` goal sets the server up before its port opens, so it can't run in parallel", "OnStartParallel", 400));

        var webserver = new type.webserver.@this(host, port?.ToInt32(), certificate, key, Context.Actor!, Webserver);
        var started = await webserver.Start(__action!.Step!.Goal!, Configure, Context);
        return started is { Success: true, Exits: false } ? Context.Ok(webserver) : data.@this<type.webserver.@this>.From(started);
    }

    // The goal that sets the server up, run in `context`, the server's own user's: found from the goal this step sits in,
    // and what it is given read here, since none of this app's variables are there.
    private async Task<data.@this> Configure(global::app.actor.context.@this context)
    {
        if (OnStart == null || await OnStart.Given() is null) return context.Ok();
        return await OnStart.Use(async call =>
            await call.Start(await call.Pick(Context, Context.App.goal.list, __action!.Step!.Goal), Context, context));
    }
}
