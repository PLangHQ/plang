namespace app.module.permission;

/// <summary>
/// Asks for permission on what the app was refused: the refusal says what it asks for. The gate's refusal names a path,
/// and the app that path is in answers, as its System, through its <c>/system/permission/HandlePermissionDenied</c>
/// (which asks its user); what it gives is kept here. A refusal that names no path (a consent said no to) asks for
/// nothing and stands. A handler that isn't there, or that refuses, is the answer as it is.
/// </summary>
[Action("request", Cacheable = false)]
public partial class request : IContext
{
    /// <summary>The error the action failed with, whole (<c>%!error%</c>).</summary>
    [IsNotNull]
    public partial data.@this<global::app.error.@this> Error { get; init; }

    [Code]
    public partial global::app.module.permission.code.IPermission Permission { get; }

    public async Task<data.@this> Start()
    {
        // the slot takes any error, as the type list holds no type of its own for an error's subclass: only a refusal
        // asks for anything, and any other error stands
        return await Error.Use(async error => error is global::app.error.PermissionDenied refused
            ? await refused.Request(Permission, Context)
            : Context.Error(error));
    }
}
