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

    /// <summary>The file of its https certificate. Left out, it answers http.</summary>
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
        if (port != null && !(port.ToDouble() is >= 0 and <= 65535 and var number && number == System.Math.Truncate(number)))
            return Context.Error<type.webserver.@this>(new global::app.error.@this(
                $"{port} is no port: one is a whole number from 0 (any that is free) to 65535", "PortRefused", 400));
        var certificate = Certificate == null ? null : await Certificate.Value();
        if (certificate == null && Key != null && await Key.Value() is not null)
            return Context.Error<type.webserver.@this>(new global::app.error.@this(
                "the key belongs to a certificate, and the step names none", "CertificateMissing", 400));

        var webserver = new type.webserver.@this(host, port?.ToInt32(), certificate, Context.Actor!, Webserver);
        var started = await webserver.Start(__action!.Step!.Goal!, Configure);
        return started is { Success: true, Exits: false } ? Context.Ok(webserver) : data.@this<type.webserver.@this>.From(started);
    }

    // The goal that sets the server up, run as the server's own user: found from the goal this step sits in, and what it
    // is given read here, since none of this app's variables are there.
    private async Task<data.@this> Configure(global::app.actor.context.@this server)
    {
        if (OnStart == null || await OnStart.Given() is null) return server.Ok();
        return await OnStart.Use(async call =>
        {
            var goal = await call.Pick(Context, Context.App.goal.list, __action!.Step!.Goal);
            if (!goal.Success || goal.Exits) return goal;
            var parameter = call["Parameter"]?.Data(Context).As<global::app.type.item.list.@this>();
            var given = new List<data.@this>();
            if (await new global::app.module.goal.Call(Context) { Name = goal, Parameter = parameter }.Bind(server, given) is { } failed) return failed;
            return await new global::app.goal.step.action.composed.@this(new global::app.module.goal.Call(server)
            {
                Name = goal,
                Parameter = server.Ok(new global::app.type.item.list.@this(given, server.App.type.list[typeof(global::app.type.item.list.@this)])),
            }, server)
            {
                Property = call.Property,
                Default = call.Default,
            }.Start(server);
        });
    }
}
