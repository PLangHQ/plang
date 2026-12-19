using Verb = global::app.type.item.path.verb;

namespace app.module.permission;

/// <summary>
/// Asks for permission on a path the app was refused: the app the path is in answers, as its System, through its
/// <c>/system/permission/HandlePermissionDenied</c> (which asks its user), and what it gives is kept here. A handler that
/// isn't there, or that refuses, is the answer as it is.
/// </summary>
[Action("request", Cacheable = false)]
public partial class request : IContext
{
    /// <summary>The place the gate refused, whole, as the refusal names it (<c>%!error.path%</c>).</summary>
    [IsNotNull]
    public partial data.@this<global::app.type.item.path.@this> Path { get; init; }

    /// <summary>What it was refused (<c>%!error.verb%</c>).</summary>
    [IsNotNull]
    public partial data.@this<global::app.type.item.choice.@this<Verb>> Verb { get; init; }

    [Code]
    public partial global::app.module.permission.code.IPermission Permission { get; }

    public async Task<data.@this> Start() => await Permission.Request(Path, Verb, Context);
}
