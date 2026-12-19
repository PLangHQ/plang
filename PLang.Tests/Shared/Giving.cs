using Verb = global::app.type.item.path.verb;

namespace PLang.Tests;

/// <summary>
/// Access given to a test's app as production gives it: the path as the app's gate refused it, in the app's own view,
/// handed to the app the path is in (its nearest app, up to the root, which
/// holds what no app holds — a url, another folder) runs <c>give access</c> for the app's identity, signed by it, and the
/// app keeps the access through its access provider, where the gate's <c>access.check</c> reads it.
/// </summary>
public static class Giving
{
    /// <summary>Gives <paramref name="app"/> access to <paramref name="path"/> for <paramref name="verbs"/> (none: every
    /// verb), and keeps it among the app's accesses.</summary>
    public static async Task Give(this global::app.@this app, global::app.type.item.path.@this path, params Verb[] verbs)
        => await app.Keep(await app.Given(path, verbs));

    /// <summary>The access <paramref name="app"/> is given to <paramref name="path"/> for <paramref name="verbs"/> (none:
    /// every verb), signed by the app the path is in, as <c>give access</c> answers it: not kept.</summary>
    public static async Task<global::app.data.@this> Given(this global::app.@this app, global::app.type.item.path.@this path, params Verb[] verbs)
    {
        var system = app.actor.list.System;
        var identity = await system.Identity(system.Context);
        if (!identity.Success) throw new global::app.error.AppException(identity.Error!);

        // the path as the app's gate refuses it: born in the app's own view, handed whole to the app the path is in
        var refused = path.Relative(system.Context);
        var holder = app.App(refused).actor.list.System.Context;
        var named = (verbs.Length == 0 ? System.Enum.GetValues<Verb>() : verbs).Select(verb => verb.ToString()).ToList();
        var given = await new global::app.goal.step.action.composed.@this(new global::app.module.access.give(holder)
        {
            Identity = holder.Ok((global::app.module.identity.Identity)(await identity.Value())!),
            Path = holder.Ok(refused),
            Verbs = new global::app.data.@this<global::app.type.item.list.@this>("", global::PLang.Tests.Shared.Make.List(named, holder), context: holder),
        }, holder).Start(holder);
        if (!given.Success) throw new global::app.error.AppException(given.Error!);
        return given;
    }

    /// <summary>Keeps <paramref name="access"/> (a signed access, whoever signed it) among <paramref name="app"/>'s
    /// accesses, through its access provider.</summary>
    public static async Task Keep(this global::app.@this app, global::app.data.@this access)
    {
        var (provider, missing) = app.Code.Get<global::app.module.access.code.IAccess>();
        if (provider == null) throw new global::app.error.AppException(missing!);
        var kept = await provider.Keep(access.As<global::app.module.access.type.access.@this>(), app.actor.list.System.Context);
        if (!kept.Success) throw new global::app.error.AppException(kept.Error!);
    }

    /// <summary>Gives <paramref name="app"/> execute on the system's programs (<c>/usr/bin</c>, <c>/bin</c>), where the
    /// terminal tests' programs are — outside every test's app.</summary>
    public static async Task GivePrograms(this global::app.@this app)
    {
        var context = app.actor.list.System.Context;
        await app.Give(context.File("//usr/bin/*"), Verb.execute);
        await app.Give(context.File("//bin/*"), Verb.execute);
    }
}
