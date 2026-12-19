using Verb = global::app.type.item.path.verb;

namespace app.module.access.type;

/// <summary>
/// An app's accesses: each one given to it, carried in a Data whose signature says who gave it and until when. The list
/// answers whether one of them lets the app act on a path.
/// </summary>
public sealed class list : global::app.type.item.list.@this<global::app.module.access.type.access.@this>, global::app.type.item.ICreate<list>
{
    /// <summary>The accesses <paramref name="items"/>, born holding <paramref name="type"/>.</summary>
    public list(IEnumerable<global::app.data.@this> items, global::app.type.@this type) : base(items, type) { }

    /// <summary>Ok when one of these accesses lets this app <paramref name="verb"/> <paramref name="path"/>: its signature
    /// verifies, its signer is the app the path is in, it is not past its expiry, and it covers the path and the verb. A row
    /// whose signature doesn't verify is skipped, never the list's failure. None: PermissionDenied, naming the path and
    /// the verb.</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this> Check(global::app.type.item.path.@this path, Verb verb,
        global::app.actor.context.@this context)
    {
        // this app's identity (its System's), and the identity of the app the path is in, which alone gives access there
        var mine = await context.App.actor.list.System.Identity(context);
        if (!mine.Success) return mine;
        var holder = context.App.App(path);
        var theirs = await holder.actor.list.System.Identity(holder.actor.list.System.Context);
        if (!theirs.Success) return theirs;
        var identity = (global::app.module.identity.Identity)(await mine.Value())!;
        var giver = (global::app.module.identity.Identity)(await theirs.Value())!;
        // each access says to whom, where and what; its signature who gave it and until when. A row's signature is kept
        // as claimed when it is read, so it is verified here before its signer is trusted.
        foreach (var data in Items(context))
        {
            if (data.Signature is not { } signature) continue;
            var verified = await new global::app.goal.step.action.composed.@this(
                new global::app.module.signing.verify(context) { Data = data }, context).Start(context);
            if (!verified.Success || await data.Value() is not global::app.module.access.type.access.@this access) continue;
            if (await access.Allows(identity, path, verb, context)
                && !(await signature.Expired(context)).Value
                && await giver.Compare(signature.Identity, context) == global::app.data.Comparison.Equal)
                return context.Ok();
        }
        return context.Error(new global::app.error.PermissionDenied(path, verb));
    }
}
