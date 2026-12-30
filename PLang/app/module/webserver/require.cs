namespace app.module.webserver;

/// <summary>
/// <c>require signature</c> — the request being answered goes on only when it carries what is required. A goal has it as
/// a step of its own, or an event runs it before the requests to a path.
/// </summary>
[Action("require", Cacheable = false)]
public partial class Require : IContext
{
    /// <summary>The request must be signed, so it is known who asks.</summary>
    [Default(false)]
    public partial data.@this<global::app.type.item.@bool.@this> Signature { get; init; }

    /// <summary>A require that names nothing lets every request through, so it is refused where it is built.</summary>
    public async Task<global::app.error.@this?> Validate()
        => Signature.HasVariable || (await Signature.Value())?.IsTruthy() == true
            ? null
            : new global::app.error.@this(
                "webserver.require requires nothing: write what the step requires, Signature=true for `require signature`",
                "RequireNothing", 400);

    public Task<data.@this> Start()
        => Task.FromResult(Context.Error(
            new global::app.error.ActionError("webserver.require isn't built yet", "NotBuiltYet", 501)));
}
