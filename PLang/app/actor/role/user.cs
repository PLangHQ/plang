namespace app.actor.role;

/// <summary>A user of the app: it acts for no one but itself.</summary>
internal sealed class user : @this
{
    internal override string Name => "User";

    internal override global::app.actor.@this In(global::app.actor.list.@this list) => list.User;

    /// <summary>None: a user never acts for the app.</summary>
    internal override System.Threading.Tasks.Task<global::app.data.@this<global::app.module.identity.Identity>> Identity(global::app.actor.context.@this context)
        => System.Threading.Tasks.Task.FromResult(new global::app.data.@this<global::app.module.identity.Identity>(value: null, context: context));
}
