namespace app.module.response;

/// <summary>
/// <c>set response status 201</c>, <c>set response header "X" to "y"</c>, <c>set cookie "theme" to "dark", expires in 30
/// days</c> — what the web server's answer carries besides what is written out.
/// </summary>
[Action("set", Cacheable = false)]
public partial class Set : IContext
{
    /// <summary>The answer's status.</summary>
    public partial data.@this<global::app.type.item.status.@this>? Status { get; init; }

    /// <summary>The answer's headers, each its name and value.</summary>
    public partial data.@this<global::app.type.item.dict.@this>? Header { get; init; }

    /// <summary>The cookies the browser is given, each its name and value.</summary>
    public partial data.@this<global::app.type.item.dict.@this>? Cookie { get; init; }

    /// <summary>How long the browser keeps the cookie. Left out, until it is closed.</summary>
    public partial data.@this<global::app.type.item.duration.@this>? Expires { get; init; }

    public Task<data.@this> Start()
        => Task.FromResult(Context.Error(
            new global::app.error.ActionError("response.set isn't built yet", "NotBuiltYet", 501)));
}
