namespace app.module.webserver;

/// <summary><c>stop webserver %server%</c> — the server takes no new request, and what runs gets to finish.</summary>
[Action("stop", Cacheable = false)]
public partial class Stop : IContext
{
    /// <summary>The running server, from <c>webserver.start</c>.</summary>
    [IsNotNull]
    public partial data.@this<type.webserver.@this> Webserver { get; init; }

    public Task<data.@this> Start()
        => Task.FromResult(Context.Error(
            new global::app.error.ActionError("webserver.stop isn't built yet", "NotBuiltYet", 501)));
}
