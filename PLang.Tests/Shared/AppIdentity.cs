namespace PLang.Tests;

/// <summary>The identity an app signs as, as production asks it: the identity code's default, asked as the app's System.
/// A test reads what the app's identity is through this; what holds it by reference (<c>%MyIdentity%</c>, the System's
/// identity) answers the same at each use.</summary>
public static class AppIdentity
{
    public static async Task<global::app.module.identity.Identity> Identity(this global::app.@this app)
    {
        var (code, missing) = app.Code.Get<global::app.module.identity.code.IIdentity>();
        if (code == null) throw new global::app.error.AppException(missing!);
        var answer = await code.Default(app.actor.list.System.Context);
        return answer.Peek() as global::app.module.identity.Identity ?? throw new global::app.error.AppException(answer.Error!);
    }

    /// <summary>What <paramref name="item"/> is as an identity in <paramref name="context"/>'s app: an identity itself, or
    /// the identity a reference to the app's identity points at now.</summary>
    public static async Task<global::app.module.identity.Identity> Identity(this global::app.type.item.@this item,
        global::app.actor.context.@this context)
    {
        var data = new global::app.data.@this("identity", item, context: context);
        var value = await data.Value();
        return value as global::app.module.identity.Identity ?? throw new global::app.error.AppException(data.Error!);
    }
}
