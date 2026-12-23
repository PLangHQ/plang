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
        var hash = context.App.type.list[typeof(global::app.module.crypto.type.hash.@this)];
        var digest = ((global::app.module.crypto.type.hash.kind.@this)hash.kind["sha256"]!).Digest();
        if (await Add(digest, context) is { } error) return context.Error(error);
        return context.Ok($"{context.Actor!.Name}:{Step?.Goal?.Address}:{Step?.Index}:{Index}:{Module.Name}.{Name}:{digest.Hash.ToBase64()}");
    }

    // What this action runs with, added to digest: for each of its options every source that may answer it (what C# or
    // the step gave, the settings, what the build froze), so whichever wins is covered. Why it can't be, else null.
    private async System.Threading.Tasks.Task<global::app.error.@this?> Add(Digest digest, actor.context.@this context)
    {
        foreach (var option in Module[Name]?.Property ?? [])
        {
            digest.Add(option.Name);
            var seed = Seed == null ? null : (option.Member as System.Reflection.PropertyInfo)?.GetValue(Seed) as global::app.data.@this;
            foreach (var given in new[] { seed, this[option.Name]?.Data(context), await context.Setting.Get(this, option.Name), Default[option.Name]?.Data(context) })
            {
                try
                {
                    // an option that names a variable is that name, whatever the variable holds
                    if (option.Type.ClrType == typeof(global::app.type.item.variable.@this) && given is { IsInitialized: true })
                        digest.Add(given.Peek().ToString() ?? "");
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

    // One value as it was given, added to digest. One that holds variables is what is written and what each of them
    // holds: together they are all it can become, whatever its type makes of them. Any other is read through its door (on
    // a Data of this read's own), so a list a .pr holds is its rows, each given in its turn.
    private async System.Threading.Tasks.Task<global::app.error.@this?> Add(global::app.data.@this? given, Digest digest, actor.context.@this context)
    {
        if (given is { IsInitialized: true, Success: true, HasVariable: true })
        {
            digest.Add("written");
            await digest.Add(given, global::app.View.Store, context);
            foreach (var variable in given.Peek().Variable)
                if (await Whole(await variable.Start(context), digest, context) is { } error) return error;
            return null;
        }
        var read = given?.Copy(context);
        if (read == null || (await read.Value()).Rows(context) is not { } rows) return await Whole(read, digest, context);
        digest.Add("rows");
        foreach (var row in rows)
        {
            digest.Add("row", row.Name);
            if (await Add(row, digest, context) is { } error) return error;
        }
        digest.Add("end");
        return null;
    }

    // A value as it stands, added to digest in one write, in the store's view, so a sensitive value counts too. One that
    // isn't there, or can't be read, is added as that: whether it matters is the action's to say when it runs.
    private async System.Threading.Tasks.Task<global::app.error.@this?> Whole(global::app.data.@this? data, Digest digest, actor.context.@this context)
    {
        if (data is not { IsInitialized: true })
        {
            digest.Add("none");
            return null;
        }
        if (data.Error is { } unread)
        {
            digest.Add("unread", unread.Key, unread.Message);
            return null;
        }
        if (await Open(data.Peek(), digest, context) is { } error) return error;
        digest.Add("value");
        await digest.Add(data, global::app.View.Store, context);
        return null;
    }

    // What the write of a value can't say by itself, its rows' too: its content is read first, so a file is written as
    // what it holds, and an action adds what it would run with.
    private async System.Threading.Tasks.Task<global::app.error.@this?> Open(global::app.type.item.@this value, Digest digest, actor.context.@this context)
    {
        if (value is @this action)
        {
            digest.Add("action", action.Module.Name, action.Name);
            return await action.Add(digest, context);
        }
        if (await value.Open(context) is { } unread) digest.Add("unread", unread.Key, unread.Message);
        foreach (var row in value.Rows(context) ?? [])
            if (await Open(row.Peek(), digest, context) is { } error) return error;
        return null;
    }
}
