using Verb = global::app.type.item.path.verb;

namespace PLang.Tests;

/// <summary>
/// A permission given to a test's app as production gives it: the path as the app's gate refused it, in the app's own
/// view, handed to the app the path is in (its nearest app, up to the root, which holds what no app holds — a url,
/// another folder), which runs <c>give permission</c> for the app's identity, signed by it; the app keeps it through its
/// permission provider, where the gate's <c>permission.check</c> reads it.
/// </summary>
public static class Giving
{
    // permission-gate stage 3 turns `give` round: named with no period it is for the run, and `Always` takes `Run`'s
    // place. A test says which it means, written as the catalog of the day takes it, so what it asserts holds on both
    // sides of the change.

    /// <summary>The options that make a <c>give</c> last for good.</summary>
    public static (string name, object? value)[] ForGood(this global::app.actor.context.@this context)
        => context.App.Module("permission")["give"]!.Property["Always"] != null ? [("Always", true)] : [];

    /// <summary>The options that make a <c>give</c> last for the run alone.</summary>
    public static (string name, object? value)[] ForTheRun(this global::app.actor.context.@this context)
        => context.App.Module("permission")["give"]!.Property["Run"] != null ? [("Run", true)] : [];

    /// <summary>Gives <paramref name="app"/> permission on <paramref name="path"/> for <paramref name="verbs"/> (none:
    /// every verb), and keeps it among the app's permissions.</summary>
    public static async Task Give(this global::app.@this app, global::app.type.item.path.@this path, params Verb[] verbs)
        => await app.Keep(await app.Given(path, verbs));

    /// <summary>The permission <paramref name="app"/> is given on <paramref name="path"/> for <paramref name="verbs"/>
    /// (none: every verb), signed by the app the path is in, as <c>give permission</c> answers it: not kept.</summary>
    public static async Task<global::app.data.@this> Given(this global::app.@this app, global::app.type.item.path.@this path, params Verb[] verbs)
    {
        var system = app.actor.list.System;
        var identity = await system.Identity(system.Context);
        if (!identity.Success) throw new global::app.error.AppException(identity.Error!);

        // the path as the app's gate refuses it: born in the app's own view, handed whole to the app the path is in
        var refused = path.Relative(system.Context);
        var holder = app.App(refused).actor.list.System.Context;
        var named = (verbs.Length == 0 ? System.Enum.GetValues<Verb>() : verbs).Select(verb => verb.ToString()).ToList();
        // each handed as the Data it is: a %variable% would have the path formed anew, in the holder's view. A ready
        // Data keeps its own name, so each is born with its option's
        var given = await global::PLang.Tests.Shared.Make.Action(holder, "permission", "give",
        [
            ("Identity", new global::app.data.@this<global::app.module.identity.Identity>("Identity", (global::app.module.identity.Identity)(await identity.Value())!, context: holder)),
            ("Path", new global::app.data.@this<global::app.type.item.path.@this>("Path", refused, context: holder)),
            ("Verbs", new global::app.data.@this<global::app.type.item.list.@this>("Verbs", global::PLang.Tests.Shared.Make.List(named, holder), context: holder)),
            .. holder.ForGood(),
        ]).Start(holder);
        if (!given.Success) throw new global::app.error.AppException(given.Error!);
        return given;
    }

    /// <summary>Keeps <paramref name="given"/> (a path's Data carrying its permission, whoever signed it) among
    /// <paramref name="app"/>'s permissions, through its permission provider.</summary>
    public static async Task Keep(this global::app.@this app, global::app.data.@this given)
    {
        var (provider, missing) = app.Code.Get<global::app.module.permission.code.IPermission>();
        if (provider == null) throw new global::app.error.AppException(missing!);
        var kept = await provider.Keep(given.As<global::app.type.item.path.@this>(), app.actor.list.System.Context);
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
