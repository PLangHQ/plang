using Digest = app.module.crypto.type.hash.digest.@this;

namespace app.goal.step.action;

public partial class @this
{
    /// <summary>What tells this run of this action from every other, as text: who runs it, where it stands (its goal's
    /// address, its step, its place in the step), what it is, and a digest of what it runs with. The values themselves
    /// are never in it. A value with no written form can't be told from another, so the answer is why
    /// (<c>CacheKeyNeeded</c>).</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this> Fingerprint(actor.context.@this context)
    {
        var digest = Sha256(context).Digest();
        if (await Add(digest, context) is { } error) return context.Error(error);
        return context.Ok($"{context.Actor!.Name}:{Step?.Goal?.Address}:{Step?.Index}:{Index}:{Module.Name}.{Name}:{digest.Hash.ToBase64()}");
    }

    // What this action runs with, added to digest: for each of its options every source that may answer it (what C# or
    // the step gave, the settings, what the build froze), so whichever wins is covered. Why it can't be, else null.
    private async System.Threading.Tasks.Task<global::app.error.@this?> Add(Digest digest, actor.context.@this context)
    {
        foreach (var option in Module[Name]?.Property ?? [])
        {
            Mark(digest, option.Name);
            var seed = Seed == null ? null : (option.Member as System.Reflection.PropertyInfo)?.GetValue(Seed) as global::app.data.@this;
            foreach (var given in new[] { seed, this[option.Name]?.Data(context), await context.Setting.Get(this, option.Name), Default[option.Name]?.Data(context) })
            {
                try
                {
                    // an option that names a variable is that name, whatever the variable holds
                    if (option.Type.Name == "variable" && given is { IsInitialized: true }) Mark(digest, given.Peek().ToString() ?? "");
                    else if (await Add(given, digest, context) is { } error) return error;
                }
                catch (global::app.error.AppException unwritten)
                {
                    return new global::app.error.@this(
                        $"{Module.Name}.{Name}'s {option.Name} can't be part of a cache key. Name a key: `cache for 10 minutes, key \"x\"`",
                        "CacheKeyNeeded", 400) { list = [unwritten.Error] };
                }
            }
        }
        return null;
    }

    // One value as it is now, added to digest. One that holds variables is what is written and what each of them holds:
    // together they are all it can become, whatever its type makes of them. Any other is read through its door (on a Data
    // of this read's own), so a list a .pr holds is its rows and a file is what it holds. One that isn't there, or can't
    // be read, is added as that: whether it matters is the action's to say when it runs. Rows are added one by one; an
    // action held as a value is what it would run with.
    private async System.Threading.Tasks.Task<global::app.error.@this?> Add(global::app.data.@this? given, Digest digest, actor.context.@this context)
    {
        if (given is not { IsInitialized: true })
        {
            Mark(digest, "none");
            return null;
        }
        if (given.Success && given.HasVariable)
        {
            Mark(digest, "written", (await given.Digest(global::app.View.Store, Sha256(context), context)).ToBase64());
            foreach (var variable in given.Peek().Variable)
                if (await Add(await variable.Start(context), digest, context) is { } error) return error;
            return null;
        }
        var read = given.Copy(context);
        var value = await read.Value();
        if ((read.Success ? await value.Open(context) : read.Error) is { } unread)
        {
            Mark(digest, "unread", unread.Key, unread.Message);
            return null;
        }
        if (value is @this action)
        {
            Mark(digest, "action", action.Module.Name, action.Name);
            return await action.Add(digest, context);
        }
        if (value.Rows(context) is { } rows)
        {
            Mark(digest, "rows", value.Type.Name);
            foreach (var row in rows)
            {
                Mark(digest, "row", row.Name);
                if (await Add(row, digest, context) is { } error) return error;
            }
            Mark(digest, "end");
            return null;
        }
        // the store's view, so a sensitive value counts too
        Mark(digest, "value", (await read.Digest(global::app.View.Store, Sha256(context), context)).ToBase64());
        return null;
    }

    // The kind of hash a fingerprint is taken by.
    private global::app.module.crypto.type.hash.kind.@this Sha256(actor.context.@this context)
        => new global::app.module.crypto.type.hash.kind.sha256.@this(context.App.type.list["hash"]);

    // Words added to digest, each after its length, so no two different runs of words add the same bytes.
    private void Mark(Digest digest, params string[] words)
    {
        foreach (var word in words) digest.Add(System.Text.Encoding.UTF8.GetBytes($"{word.Length}:{word}"));
    }
}
