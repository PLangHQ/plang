namespace PLang.Tests;

/// <summary>The identity an app signs as, as production asks it: the identity code's default. A test reads what the app's
/// identity is through this; <c>%MyIdentity%</c> answers the same at each read.</summary>
public static class AppIdentity
{
    public static async Task<global::app.module.identity.Identity> Identity(this global::app.@this app)
    {
        var (code, missing) = app.Code.Get<global::app.module.identity.code.IIdentity>();
        if (code == null) throw new global::app.error.AppException(missing!);
        var answer = await code.Default(app.actor.list.System.Context);
        return answer.Peek() as global::app.module.identity.Identity ?? throw new global::app.error.AppException(answer.Error!);
    }
}
