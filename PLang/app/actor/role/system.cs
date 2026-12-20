namespace app.actor.role;

/// <summary>The app's system: it acts for the app, as the app's identity.</summary>
internal sealed class system : @this
{
    internal override string Name => "System";

    internal override global::app.actor.@this In(global::app.actor.list.@this list) => list.System;

    /// <summary>The app's identity: the identity code's answer, the one place it is asked.</summary>
    internal override async System.Threading.Tasks.Task<global::app.data.@this<global::app.module.identity.Identity>> Identity(global::app.actor.context.@this context)
    {
        var (code, missing) = context.App.Code.Get<global::app.module.identity.code.IIdentity>();
        if (code == null) return context.Error<global::app.module.identity.Identity>(missing!);
        return await code.Default(context);
    }
}
