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
    public async Task<global::app.data.@this> Check(global::app.data.@this<global::app.type.item.path.@this> path,
        global::app.data.@this<global::app.type.item.choice.@this<Verb>> verb,
        global::app.actor.context.@this context)
        => await path.Use(place => verb.Use(async asked =>
        {
            var store = context.App.store;
            // the permission on this place, found by its key, and every glob: a row that doesn't read is kept as it read,
            // and the check skips it; a table that can't be read is the answer
            var exact = await store.Get<global::app.type.item.path.@this>(Exact, Key(place, asked.Value, context));
            var globs = await store.GetAll<global::app.type.item.path.@this>(Glob);
            if (!globs.Success) return globs;
            // this app's identity (its System's), and the identity of the app the place is in, which alone gives there
            var mine = await context.App.actor.list.System.Identity(context);
            if (!mine.Success) return mine;
            var holder = context.App.App(place);
            var theirs = await holder.actor.list.System.Identity(holder.actor.list.System.Context);
            if (!theirs.Success) return theirs;
            var identity = (global::app.module.identity.Identity)(await mine.Value())!;
            var giver = (global::app.module.identity.Identity)(await theirs.Value())!;
            foreach (var row in (global::app.data.@this[])[exact, .. (await globs.Value())!.Items(context)])
            {
                // a row counts by its own signature, verified (its expiry with it) before its signer is trusted: one
                // carried inside another's signed value (a snapshot's) has none of its own, and counts for nothing
                if (row.Signature is not { } signature) continue;
                var verified = await new global::app.goal.step.action.composed.@this(
                    new global::app.module.signing.verify(context) { Data = row }, context).Start(context);
                if (!verified.Success || await row.Value() is not global::app.type.item.path.@this given) continue;
                if (await new global::app.data.@this("permission", row.Properties["permission"], parent: row).Value<Permission>()
                    is not { } permission) continue;
                if (given.Covers(place) && await permission.Allows(identity, asked.Value, context)
                    && await giver.Compare(signature.Identity, context) == global::app.data.Comparison.Equal)
                    return context.Ok();
            }
            return context.Error(new global::app.error.PermissionDenied(place, asked.Value));
        }));

    // the row is the Data as its giver signed it, kept under each verb its permission allows; saving writes it as it is,
    // so the giver's signature is the one it holds
    public async Task<global::app.data.@this> Keep(global::app.data.@this<global::app.type.item.path.@this> given,
        global::app.actor.context.@this context)
        => await given.Use(async path =>
        {
            // a permission counts by its own signature: one with none (held under another's, a snapshot's) is refused,
            // never signed here by the keeper
            if (given.Signature is null)
                return context.Error(new global::app.error.@this(
                    $"the permission on '{path}' carries no signature of its own to keep", "PermissionUnsigned", 400));
            var held = new global::app.data.@this("permission", given.Properties["permission"], parent: given);
            if (await held.Value<Permission>() is not { } permission)
                return context.Error(held.Error ?? new global::app.error.@this(
                    $"'{path}' carries no permission to keep", "PermissionInvalid", 400));
            var table = path.Glob is null ? Exact : Glob;
            foreach (var verb in permission.Verbs)
                if (await context.App.store.Set(table, Key(path, verb, context), given) is { Success: false } failed) return failed;
            return context.Ok();
        });

    // the key a permission is kept and found under: the verb and the place as the path writes itself in the asking app
    // (/own/x, //etc/hostname), one form for every way the place was typed. No IO reads it: it is a name in the store.
    internal string Key(global::app.type.item.path.@this path, Verb verb, global::app.actor.context.@this context)
        => $"{verb}!{path.Relative(context)}";
}
