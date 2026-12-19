namespace app.module.permission.code;

/// <summary>
/// What answers whether the app may act on a path its kind's own rules don't allow: the permission module's provider. The
/// default keeps each permission the app was given as its own row; a provider of its own may keep them anywhere.
/// </summary>
public interface IPermission : global::app.module.code.ICode
{
    /// <summary>Ok when the app was given permission to <paramref name="verb"/> <paramref name="path"/> by the app the path
    /// is in; else PermissionDenied naming them. A carrier that failed is the answer as it is.</summary>
    Task<global::app.data.@this> Check(global::app.data.@this<global::app.type.item.path.@this> path,
        global::app.data.@this<global::app.type.item.choice.@this<global::app.type.item.path.verb>> verb,
        global::app.actor.context.@this context);

    /// <summary>Keeps <paramref name="given"/>, a path's Data carrying its permission (<c>%x!permission%</c>), among the
    /// app's permissions, as its giver signed it: never signed again, and judged only when a check reads it.</summary>
    Task<global::app.data.@this> Keep(global::app.data.@this<global::app.type.item.path.@this> given,
        global::app.actor.context.@this context);
}
