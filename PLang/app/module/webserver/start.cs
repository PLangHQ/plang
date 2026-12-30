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

    public Task<data.@this<type.webserver.@this>> Start()
        => Task.FromResult(Context.Error<type.webserver.@this>(
            new global::app.error.ActionError("webserver.start isn't built yet", "NotBuiltYet", 501)));
}
