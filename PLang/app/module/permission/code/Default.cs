using Verb = global::app.type.item.path.verb;
using Permission = global::app.module.permission.type.permission.@this;

namespace app.module.permission.code;

/// <summary>
/// The default permission provider: each permission the app was given is its own row in the app's store, the path's Data
/// carrying it (<c>%x!permission%</c>) as its giver signed and sent it, under each verb it allows and the place its path
/// names, in <c>permission.exact</c>, or <c>permission.glob</c> when its path holds a wildcard. A check reads the exact
/// row for its verb and place, walks the globs, and counts a row only when its own signature verifies and its signer is
/// the app the place is in.
/// </summary>
public sealed class Default : IPermission
{
    public string Name => "default";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    /// <summary>The table a path's permissions are kept in: one holding a wildcard is walked by every check, any other is
    /// found by its key.</summary>
    internal const string Exact = "permission.exact", Glob = "permission.glob";

    // each carrier is opened where its value is used; a failed one is the answer as it is
    public async Task<global::app.data.@this> Check(global::app.module.permission.check action)
        => await action.Path.Use(place => action.Verb.Use(async asked =>
        {
            var context = action.Context;
            // a path that stands as written (in the app's own folder, or the os folder to read or run) is asked about where
            // the gate finds it, since a link there may lead out: the entry itself for a delete, else where it lands. Any
            // other is asked about as it is: the gate hands its own place, and for a move that is a link's entry, which
            // landed again would be judged as what it leads to
            if (place.Standing(asked.Value, context.Filesystem))
            {
                var found = asked.Value is Verb.delete ? place.Spot(context.Filesystem) : place.Location(context.Filesystem);
                if (found is null) return context.Error(place.Loop);
                if (found.Standing(asked.Value, context.Filesystem)) return context.Ok();
                place = found;
            }
            // an app's stores are given by no permission, so there is nothing to ask for
            if (place.IsStore(context.Filesystem)) return context.Error(new global::app.error.StoreDenied(place, asked.Value));
            // this app's identity (its System's), and the identity of the app the place is in, which alone gives there
            var mine = await context.App.actor.list.System.Identity(context);
            if (!mine.Success) return mine;
            var holder = context.App.App(place);
            var theirs = await holder.actor.list.System.Identity(holder.actor.list.System.Context);
            if (!theirs.Success) return theirs;
            var identity = (global::app.module.identity.Identity)(await mine.Value())!;
            var giver = (global::app.module.identity.Identity)(await theirs.Value())!;

            // the ones given to this execution for its run first, in its memory
            foreach (var path in context.Given.Items)
                if (await Counts(path, held: true)) return context.Ok();

            // then the stored: the permission on this place, found by its key, and every glob, read through the store at
            // each ask. A path that doesn't read is kept as it read, and the check skips it; a table that can't be read
            // is the answer
            var store = context.App.store;
            var exact = await store.Get<global::app.type.item.path.@this>(Exact, Key(place, asked.Value, context));
            var globs = await store.GetAll<global::app.type.item.path.@this>(Glob);
            if (!globs.Success) return globs;
            foreach (var path in (global::app.data.@this[])[exact, .. (await globs.Value())!.Items(context)])
                if (await Counts(path, held: false)) return context.Ok();
            // refused in the form it is kept under (Key), so that is what a person is asked for and what is signed
            return context.Error(new global::app.error.PermissionDenied(place.Relative(context), asked.Value));

            // whether the given path lets this app do what it asks here. It counts by its own signature, checked (its hash
            // and signer) by the read that brought it: one carried inside another's signed value (a snapshot's) has none of
            // its own. A permission for a run alone counts only where it is held, in that run's memory: one that reached the
            // store by any route never outlives its run.
            async Task<bool> Counts(global::app.data.@this path, bool held)
            {
                // its window is asked now, at each use: a held one sits in the run's memory past its read, and a past
                // end counts for nothing
                // one that asserts a contract is for something else
                if (path.Signature?.First is not { } signature || (await signature.Expired(context)).Value
                    || !await signature.Asserts(null, context) || await path.Value() is not global::app.type.item.path.@this given) return false;
                if (await Permission(path).Value<Permission>() is not { } permission || permission.Run != held) return false;
                return given.Covers(place) && await permission.Allows(identity, asked.Value, context)
                    && await giver.Compare(signature.Identity, context) == global::app.data.Comparison.Equal;
            }
        }));

    // the row is the Data as its giver signed it, kept under each verb its permission allows; saving writes it as it is,
    // so the giver's signature is the one it holds
    public async Task<global::app.data.@this> Keep(global::app.data.@this<global::app.type.item.path.@this> given,
        global::app.actor.context.@this context)
        => await given.Use(async path =>
        {
            // a permission counts by its own signature: one with none (held under another's, a snapshot's) is refused,
            // never signed here by the keeper
            if (given.Signature?.First is not { } signature)
                return context.Error(new global::app.error.@this(
                    $"the permission on '{path}' carries no signature of its own to keep", "PermissionUnsigned", 400));
            // one that asserts a contract is for something else, as one from inside an encryption is
            if (!await signature.Asserts(null, context))
                return context.Error(new global::app.error.@this(
                    $"the permission on '{path}' is signed with a contract, which gives no permission", "ContractMismatch", 400));
            var data = Permission(given);
            if (await data.Value<Permission>() is not { } permission)
                return context.Error(data.Error ?? new global::app.error.@this(
                    $"'{path}' carries no permission to keep", "PermissionInvalid", 400));
            // an app's stores are given by no permission, so none is kept for them, held or stored
            if (path.IsStore(context.Filesystem))
                return context.Error(new global::app.error.StoreDenied(path, permission.Verbs.DefaultIfEmpty(Verb.read).First()));
            // one for the run alone is held by the asking execution, in its memory, never stored
            if (permission.Run)
            {
                context.Given.Add(given);
                return context.Ok();
            }
            var table = path.Glob is null ? Exact : Glob;
            foreach (var verb in permission.Verbs)
                if (await context.App.store.Set(table, Key(path, verb, context), given) is { Success: false } failed) return failed;
            return context.Ok();
        });

    /// <summary>The goal an app asks with, as its System, when another asks it for a permission on a place it holds.</summary>
    internal const string Handler = "/system/permission/HandlePermissionDenied";

    // the place's app asks, in an execution of its System's own made for the ask (the asker's cancellation its), handed
    // the path as the asker's gate refused it, whole; the permission it gives is kept where the asker runs
    public async Task<global::app.data.@this> Request(global::app.data.@this<global::app.type.item.path.@this> path,
        global::app.data.@this<global::app.type.item.choice.@this<Verb>> verb,
        global::app.actor.context.@this context)
        => await path.Use(async place =>
        {
            var mine = await context.App.actor.list.System.Identity(context);
            if (!mine.Success) return mine;
            var holder = context.App.App(place);
            var system = holder.actor.list.System;
            // the public key alone, as another app reads it off a signature: the private key stays in the asking app
            var identity = global::app.module.identity.Identity.Create(((global::app.module.identity.Identity)(await mine.Value())!).PublicKey,
                holder.type.list[typeof(global::app.module.identity.Identity)])!;
            var goal = await holder.goal.list.Find(Handler);
            if (!goal.Success) return goal;
            using var asking = system.Context.Child(system, context.CancellationToken);
            var properties = new global::app.type.item.dict.@this(holder.type.list[typeof(global::app.type.item.dict.@this)])
                .Set(asking.Ok(identity).Copy("identity")).Set(path.Copy("path")).Set(verb.Copy("verb"))
                // where the asking app is, which it can't choose as it does its name: the whole place, never the / it is
                // to itself
                .Set(asking.Ok<global::app.type.item.path.@this>(context.App.filesystem.root.Full).Copy("folder"));
            // the goal reads what is asked by name, and whole as its first %!data%
            await using var frame = asking.call.Push([asking.Ok(properties).Copy("!data")], await asking.call.Setting());
            var given = await new global::app.goal.step.action.composed.@this(new global::app.module.goal.Call(asking)
            {
                Name = goal,
                Parameter = new global::app.type.item.list.@this(properties.Entries(asking).ToList(), holder.type.list["list"]),
            }, asking).Start(asking);
            if (!given.Success) return given;
            return await Keep(given.As<global::app.type.item.path.@this>(), context);
        });

    // the permission a path's Data carries (%x!permission%), whole: opened as a permission by who reads it
    private global::app.data.@this Permission(global::app.data.@this path)
        => new("permission", path.Properties["permission"], parent: path);

    // the key a permission is kept and found under: the verb and the place as the path writes itself in the asking app
    // (/own/x, //etc/hostname), one form for every way the place was typed. No IO reads it: it is a name in the store.
    internal string Key(global::app.type.item.path.@this path, Verb verb, global::app.actor.context.@this context)
        => $"{verb}!{path.Relative(context)}";
}
