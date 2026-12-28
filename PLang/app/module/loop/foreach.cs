using app;

namespace app.module.loop;

/// <summary>
/// Iterates over a collection, running the remaining actions in the step for each item.
/// Supports dictionaries (key/value), lists (index/value), and any IEnumerable.
/// Respects goal.return (Returned flag) and cancellation.
/// </summary>
[Action("foreach")]
public partial class Foreach : IContext, IStep, IScope, ILoop
{
    /// <summary>At the build's walk: the item is known by the type of what its collection is of, not by a value, when the
    /// store knows the collection and that; else it isn't known, whatever it held.</summary>
    public async Task<app.error.@this?> Scope()
    {
        if (await Item!.Value() is not { } named) return null;
        var element = Collection.IsVariable && Collection.Peek().Variable[0].Known(Context) is { IsInitialized: true, Success: true, Type: { } type }
            ? Context.App.type.list.schema.Each(type)
                ?? (type is { Schema: null, kind.IsEmpty: false } && Context.App.type.list.Contains(type.kind.Name) ? Context.App.type.list[type.kind.Name] : null)
            : null;
        if (element == null) await Context.Variable.Remove(named.Code.Root.Name);
        else await named.Set(new data.@this(named.Name, new global::app.type.item.@null.@this(element), element, context: Context), Context);
        return null;
    }

    public partial data.@this Collection { get; init; }
    /// <summary>The variable each element is bound to — <c>%item%</c> when not named.</summary>
    [Default("item")]
    public partial data.@this<app.type.item.variable.@this>? Item { get; init; }
    /// <summary>The variable each key (dict key or list index) is bound to — unbound when not named.</summary>
    public partial data.@this<app.type.item.variable.@this>? Key { get; init; }

    /// <summary>Runs its items side by side (<c>foreach %goals% in parallel(cpu: 2), call goal X, write to %task%</c>):
    /// each item as a task, at most <c>cpu</c> at once. The loop answers a task at once and the step goes on; waited
    /// for, the task answers <c>{count, complete}</c> once every item has run, or the first item's failure. Left out,
    /// the items run one after another.</summary>
    public partial data.@this<app.type.item.parallel.@this>? Parallel { get; init; }

    public async Task<data.@this> Start()
    {
        // Item is %item% unless the step names one ([Default])
        if (await Item!.Value() is not { } itemVariable) return Item;
        var keyVariable = Key is { IsInitialized: true } ? await Key.Value() : null;

        // The actions after this foreach in the step's chain: the keeps at its end that hold the step's answer
        // (`write to %r%`) keep the loop's, and the actions between the loop and them are what each item runs (a
        // `set %seen% = %item%` among them, and a sort's write-back: it updates the list the sort read). The Handled
        // flag below stops the outer chain from re-running them.
        var bodyActions = Step?.Code.After(__action!) ?? [];
        var keeps = new List<global::app.goal.step.action.@this>();
        global::app.goal.step.action.@this? before = null;
        foreach (var action in bodyActions)
        {
            if (action.IsAnswer && !action.Updates(before)) keeps.Add(action);
            else keeps.Clear();
            before = action.Anchor(before);
        }
        // an item's turn is the step's own chain, from the action after this one up to those keeps
        System.Func<global::app.actor.context.@this, Task<data.@this>> body = context => Step is { Code: var code } && bodyActions.Count > 0
            ? code.Start(context, code.CountRaw - bodyActions.Count, code.CountRaw - keeps.Count)
            : Task.FromResult(context.Ok());

        // in parallel the loop answers a task at once; one after another, {count, complete} once the items have run
        var answered = Parallel != null && await Parallel.ToBooleanAsync() && await Parallel.Value() is { } side && Step?.Goal is { } goal
            ? Context.Ok(Started(goal, side, itemVariable, keyVariable, body))
            : await Run(itemVariable, keyVariable, body);
        if (answered.Returned || !answered.Success) return answered;

        // what its keeps keep is the loop's answer, as %!data% is an action's once it has answered
        if (keeps.Count > 0) await Context.Variable.Set("!data", answered);
        foreach (var keep in keeps)
        {
            answered = await keep.Follow(answered, Context);
            if (!answered.Success) return answered;
        }
        answered.Handled = bodyActions.Count > 0;
        return answered;
    }

    /// <summary>The items one after another, each run of the body a call whose frame binds %item% (and %key%): the
    /// loop's own names end with it — an outer loop's %item% is its own again after a nested one — while the body's
    /// other writes (a running total) reach the caller. Answers <c>{count, complete}</c>, or the first return or
    /// failure of the body; what an event stopped (Handled) ends that item's turn only. A cancel inside an item leaves
    /// the rest of it, and it isn't counted.</summary>
    private async Task<data.@this> Run(global::app.type.item.variable.@this itemVariable,
        global::app.type.item.variable.@this? keyVariable, System.Func<global::app.actor.context.@this, Task<data.@this>> body)
    {
        int count = 0;
        // one ask for the loop: every item's frame is pushed through this door, on this context
        var setting = await Context.call.Setting();
        await foreach (var (names, failed) in Bound(itemVariable, keyVariable))
        {
            if (failed != null) return failed;
            if (Context.CancellationToken.IsCancellationRequested)
                return await Result(count, complete: false);
            try
            {
                await using (Context.call.Push(names, setting))
                {
                    var result = await body(Context);
                    if (Ends(result)) return result;
                }
            }
            catch (System.OperationCanceledException) when (Context.CancellationToken.IsCancellationRequested)
            {
                return await Result(count, complete: false);
            }
            count++;
        }
        return await Result(count, complete: true);
    }

    // what an item's turn answers ends the loop with it: a return or a failure
    private bool Ends(data.@this result) => result.Returned || !result.Success;

    /// <summary>Each element of the collection as the names a run of the body binds — %item%, and %key% when one is
    /// named — or, for a collection or an element that fails to read, that failure (and no more). The collection is read
    /// here, in the loop's step (a template renders, a reference resolves); a value-less one (the null citizen, an absent
    /// slot) has no elements. Each element is as it is here, as a set reads a value.</summary>
    private async System.Collections.Generic.IAsyncEnumerable<(System.Collections.Generic.List<data.@this> Names, data.@this? Failed)> Bound(
        global::app.type.item.variable.@this itemVariable, global::app.type.item.variable.@this? keyVariable)
    {
        var collection = await Collection.Value();
        if (!Collection.Success) { yield return ([], Collection); yield break; }
        if (collection == null || collection.IsNull || collection.Peek() == null) yield break;
        // Data owns enumeration: dicts yield (dictKey, value), lists yield (index, element)
        foreach (var (key, item) in await Collection.EnumerateItems())
        {
            var settled = await item.Settle();
            if (!settled.Success) { yield return ([], settled); yield break; }
            var names = new List<data.@this> { settled.Copy(itemVariable.Name) };
            if (keyVariable != null) names.Add(key.Copy(keyVariable.Name));
            yield return (names, null);
        }
    }

    /// <summary>The loop as a task of its actor's: each item a task of its own, run in a context of its own whose first
    /// frame binds the item (and its key) and reads through to the frame the loop is in, at most
    /// <paramref name="side"/>'s cpu at once; it ends when every item has, answering <c>{count, complete}</c>, or the
    /// first item's failure.</summary>
    private global::app.task.@this Started(global::app.goal.@this goal, global::app.type.item.parallel.@this side,
        global::app.type.item.variable.@this itemVariable, global::app.type.item.variable.@this? keyVariable,
        System.Func<global::app.actor.context.@this, Task<data.@this>> body)
    {
        var from = Context.call.Current;
        var actor = Context.Actor;
        return actor.Task.Start(goal, async token =>
        {
            // the places items wait for; never disposed here, as an item already started may still be waiting
            var places = new System.Threading.SemaphoreSlim(side.At);
            var items = new List<global::app.task.@this>();
            await foreach (var (names, unread) in Bound(itemVariable, keyVariable))
            {
                if (unread != null) return unread;
                items.Add(actor.Task.Start(goal, async token =>
                {
                    await places.WaitAsync(token);
                    try
                    {
                        using var child = Context.Child(actor, token);
                        await using (child.call.Isolate(names, await child.call.Setting(), caller: from))
                        {
                            var result = await body(child);
                            // the loop holds each item's answer until the last has ended: one that went well answers of the
                            // loop's context, so nothing of its own (its variables, what it returned) is held with it
                            return result.Success ? Context.Ok() : result;
                        }
                    }
                    finally { places.Release(); }
                }));
            }
            var ended = await System.Threading.Tasks.Task.WhenAll(items.Select(item => item.Wait(token)));
            if (ended.FirstOrDefault(result => !result.Success) is { } failed) return failed;
            return await Result(ended.Length, complete: !token.IsCancellationRequested);
        });
    }

    /// <summary>
    /// The foreach result, born as a native <c>dict</c> — <c>count</c> (how many items ran) and
    /// <c>complete</c> (false when cancelled). A plain-data result, so it rides as a dict, not a dedicated type.
    /// </summary>
    private async Task<data.@this> Result(int count, bool complete)
        => await Context.App.type.list["dict"].Create(
            new Dictionary<string, object?> { ["count"] = (long)count, ["complete"] = complete }, Context);
}
