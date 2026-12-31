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
        if (Module[Name] is not { } action) return null;
        // the same step on another data source answers other rows, and so does a goal it calls
        try
        {
            var part = await context.App.goal.list.Setup.source.Part(this, context);
            digest.Add("source", part.Count.ToString());
            digest.Add([.. part]);
        }
        // a key that can't say which one it is on would be another's too
        catch (global::app.error.AppException untold) { return untold.Error; }
        foreach (var option in action.Property)
        {
            digest.Add(option.Name);
            // the real value, a sensitive one too: its class is asked, as nothing else on the seed answers one by name
            var seed = Seed?.GetType().GetProperty(option.Name)?.GetValue(Seed) as global::app.data.@this;
            foreach (var given in new[] { seed, this[option.Name]?.Data(context), await context.Setting.Get(this, option.Name), Default[option.Name]?.Data(context) })
            {
                try
                {
                    if (option.Type.ClrType != typeof(global::app.type.item.variable.@this) || given is not { IsInitialized: true })
                    {
                        if (await Add(given, digest, context) is { } error) return error;
                        continue;
                    }
                    // an option that names a variable is that name; an action whose answer may be kept reads the
                    // variable, so what it holds counts too, and any other may write it, whatever it held
                    digest.Add(given.Peek().ToString() ?? "");
                    if (!action.Cacheable) continue;
                    foreach (var variable in given.Peek().Variable)
                        if (await Whole(await variable.Start(context), digest, context) is { } error) return error;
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
        if (read == null || await read.Value() is not { } value || value.Rows(context) is not { } rows) return await Whole(read, digest, context);
        digest.Add("rows");
        if (await Beside(read, value, digest, context) is { } refused) return refused;
        foreach (var row in rows)
        {
            digest.Add("row", row.Name);
            if (await Add(row, digest, context) is { } error) return error;
        }
        digest.Add("end");
        return null;
    }

    // A value as it stands, added to digest: read through its door (on a Data of this read's own), so a file is what it
    // holds and a template what it renders to now, then in one write, in the store's view, so a sensitive value counts
    // too. One that isn't there, or can't be read, is added as that: whether it matters is the action's to say when it
    // runs.
    private async System.Threading.Tasks.Task<global::app.error.@this?> Whole(global::app.data.@this? data, Digest digest, actor.context.@this context)
    {
        if (data is not { IsInitialized: true })
        {
            digest.Add("none");
            return null;
        }
        var read = data.Copy(context);
        var value = read.Peek();
        try { value = await read.Value(); }
        // a template that names what isn't there throws it
        catch (global::app.error.AppException unfilled) { read.Fail(unfilled.Error); }
        if (await Beside(read, value, digest, context) is { } error) return error;
        if (read.Error is { } unread)
        {
            digest.Add("unread", unread.Key, unread.Message, unread.Status.Code.ToString());
            return null;
        }
        if (await Open(value, value.Rows(context), digest, context) is { } refused) return refused;
        // what a template or a computed value answers now is never kept, so it is added beside what it is
        if (!ReferenceEquals(value, read.Peek()))
        {
            digest.Add("now");
            await digest.Add(new global::app.data.@this("", value, context: context), global::app.View.Store, context);
        }
        digest.Add("value");
        await digest.Add(read, global::app.View.Store, context);
        return null;
    }

    // What is read beside a value and its write can't say: everyone who signed it and what each asserts (never a
    // nonce, times or bytes: they are new each time one is made), who sent it, what its properties hold unread, and what it
    // came from (the file a dict was read from, the place that file is).
    private async System.Threading.Tasks.Task<global::app.error.@this?> Beside(global::app.data.@this data,
        global::app.type.item.@this value, Digest digest, actor.context.@this context)
    {
        foreach (var signature in data.Signature?.All ?? [])
        {
            // as a verify compares them: a set, case aside
            var contract = (signature.Contract?.Text ?? []).Select(contract => contract.ToUpperInvariant())
                .Distinct().Order(System.StringComparer.Ordinal).ToArray();
            digest.Add("signed", signature.Identity.PublicKey, contract.Length.ToString());
            digest.Add(contract);
        }
        if (data.Sender is { } sender) digest.Add("sent", sender.Identity.PublicKey);
        if (data.HasProperties)
            foreach (var (name, property) in data.Properties)
                if (property is global::app.type.item.@this item
                    && await Row(new global::app.data.@this(name, item, context: context), digest, context) is { } error) return error;
        if (data.HasProperty)
            foreach (var (_, property) in data.Property.Members)
                if (await Row(property, digest, context) is { } error) return error;
        // by place, not foreach: most values came from nothing, and every row asks
        var priors = value.history.list;
        for (var i = 0; i < priors.Count; i++)
        {
            digest.Add("from");
            var from = new global::app.data.@this("", priors[i], context: context);
            await digest.Add(from, global::app.View.Store, context);
            if (await Beside(from, priors[i], digest, context) is { } error) return error;
        }
        return null;
    }

    // What the write of a value can't say by itself, its rows' too: its content is read first, so an image is written as
    // its bytes, and an action adds what it would run with.
    private async System.Threading.Tasks.Task<global::app.error.@this?> Open(global::app.type.item.@this value,
        System.Collections.Generic.IEnumerable<global::app.data.@this>? rows, Digest digest, actor.context.@this context)
    {
        if (value is @this action)
        {
            digest.Add("action", action.Module.Name, action.Name);
            return await action.Add(digest, context);
        }
        if (await value.Open(context) is { } unread) digest.Add("unread", unread.Key, unread.Message);
        if (rows == null) return null;
        foreach (var row in rows)
            if (await Row(row, digest, context) is { } error) return error;
        return null;
    }

    // A value another one holds, which that one writes: only what its write can't say, after a byte that marks its place
    // (what the first row adds is never the second's). One not read yet is written as where it is, so it is added whole.
    private async System.Threading.Tasks.Task<global::app.error.@this?> Row(global::app.data.@this row, Digest digest, actor.context.@this context)
    {
        digest.WriteByte(0);
        var value = row.Peek();
        var rows = value.Rows(context);
        if (!value.IsFinal && rows == null) return await Whole(row, digest, context);
        return await Beside(row, value, digest, context) ?? await Open(value, rows, digest, context);
    }
}
