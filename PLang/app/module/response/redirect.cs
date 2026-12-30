namespace app.module.response;

/// <summary><c>redirect to "/login"</c> — the browser is sent to another address (302).</summary>
[Action("redirect", Cacheable = false)]
public partial class Redirect : IContext
{
    /// <summary>The address the browser is sent to.</summary>
    [IsNotNull]
    public partial data.@this<global::app.type.item.text.@this> Url { get; init; }

    public Task<data.@this> Start()
        => Task.FromResult(Context.Error(
            new global::app.error.ActionError("response.redirect isn't built yet", "NotBuiltYet", 501)));
}
