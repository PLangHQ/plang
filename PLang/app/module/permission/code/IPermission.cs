namespace app.module.permission.code;

/// <summary>
/// What answers whether the app may act on a path its kind's own rules don't allow: the permission module's provider. The
/// default keeps each permission the app was given as its own row; a provider of its own may keep them anywhere.
/// </summary>
public interface IPermission : global::app.module.code.ICode
{
    /// <summary>Ok when the app was given permission to the <paramref name="action"/>'s verb on its path by the app the
    /// path is in, each permission's signature verified by its signer; else PermissionDenied naming them. A carrier that
    /// failed is the answer as it is.</summary>
    Task<global::app.data.@this> Check(global::app.module.permission.check action);

    /// <summary>Keeps <paramref name="given"/>, a path's Data carrying its permission (<c>%x!permission%</c>), among the
    /// app's permissions, as its giver signed it: never signed again, and judged only when a check reads it. One given
    /// for the run alone is held by <paramref name="context"/>, the asking execution, and never stored.</summary>
    Task<global::app.data.@this> Keep(global::app.data.@this<global::app.type.item.path.@this> given,
        global::app.actor.context.@this context);

    /// <summary>Asks the app <paramref name="path"/> is in for permission to <paramref name="verb"/> it: that app's
    /// <c>/system/permission/HandlePermissionDenied</c> runs as its System, handed the asker's identity (its public key
    /// alone), the path whole, the verb and the folder the asker is in, and what it gives is kept in <paramref name="context"/>, the asker's. A handler that isn't there,
    /// or that refuses, is the answer as it is.</summary>
    Task<global::app.data.@this> Request(global::app.data.@this<global::app.type.item.path.@this> path,
        global::app.data.@this<global::app.type.item.choice.@this<global::app.type.item.path.verb>> verb,
        global::app.actor.context.@this context);
}
