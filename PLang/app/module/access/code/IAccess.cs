namespace app.module.access.code;

/// <summary>
/// What answers whether the app may act on a path outside its own folder: the access module's provider. The default
/// keeps each access the app was given as its own row; a provider of its own may keep them anywhere.
/// </summary>
public interface IAccess : global::app.module.code.ICode
{
    /// <summary>Ok when the app was given access to <paramref name="verb"/> <paramref name="path"/> by the app the path is
    /// in; else PermissionDenied naming them. A carrier that failed is the answer as it is.</summary>
    Task<global::app.data.@this> Check(global::app.data.@this<global::app.type.item.path.@this> path,
        global::app.data.@this<global::app.type.item.choice.@this<global::app.type.item.path.verb>> verb,
        global::app.actor.context.@this context);

    /// <summary>Keeps <paramref name="access"/> among the app's accesses, as its giver signed it: never signed again, and
    /// judged only when a check reads it.</summary>
    Task<global::app.data.@this> Keep(global::app.data.@this<global::app.module.access.type.access.@this> access,
        global::app.actor.context.@this context);
}
