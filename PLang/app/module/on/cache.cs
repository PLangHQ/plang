namespace app.module.on;

/// <summary>
/// <c>on.cache</c> — a clause of the action before it: its result is cached. Before each attempt starts, a cached
/// result answers in its place (the work is skipped, and the answer is <c>%!data%</c>); after an attempt that did
/// the work, a success is stored. A recovery's result is never cached — recovery runs on the error outcome, after
/// the attempt.
/// </summary>
[Action("cache", Cacheable = false)]
public partial class OnCache : IContext, IClause, global::app.goal.step.action.attempt.IClause
{
    /// <summary>How long a result is kept.</summary>
    [IsNotNull]
    public partial global::app.data.@this<global::app.type.item.duration.@this> Duration { get; init; }
    [Default(false)]
    public partial global::app.data.@this<global::app.type.item.@bool.@this> Sliding { get; init; }
    /// <summary>The name the result is kept under. Left out, it is kept for this action with what it runs with, by the
    /// actor that runs it.</summary>
    public partial global::app.data.@this<global::app.type.item.text.@this>? Key { get; init; }

    public Task<global::app.data.@this> Start() => Task.FromResult(Context.Ok());

    // before the start it is given to the action's attempt, which begins it and ends it
    public global::app.@event.clause.@this? Event(global::app.goal.step.action.@this clause, global::app.type.item.@this item,
        string name, global::app.@event.When when)
        => string.Equals(name, "start", StringComparison.OrdinalIgnoreCase) && when == global::app.@event.When.before
            ? new(item, name, when, clause, (handler, action, result, context) => action.Take(clause, (OnCache)handler, result, context))
            : null;

    public void Bind(global::app.goal.step.action.@this clause, global::app.@event.on.@this on)
        => on.Add(Event(clause, on.item!, "start", global::app.@event.When.before)!);

    // what this attempt's result is kept under, and for how long (sliding: counted again at each hit); none on a hit
    private string? _key;
    private CacheSettings? _setting;

    /// <summary>Before an attempt starts: a cached result answers in its place (handled — the work is skipped);
    /// a miss lets it run. What is no duration is the answer, and the attempt doesn't run.</summary>
    public Task<global::app.data.@this> Begin(global::app.goal.step.action.@this action, global::app.data.@this result,
        actor.context.@this context)
        => Duration.Use(duration => Begin(duration, action, result, context));

    private async Task<global::app.data.@this> Begin(global::app.type.item.duration.@this duration, global::app.goal.step.action.@this action,
        global::app.data.@this result, actor.context.@this context)
    {
        var sliding = (await Sliding.Value())?.IsTruthy() == true;
        // every key under `step:`, so no step reaches what another owner keeps in the app's cache (an arrival's `nonce:`);
        // the key a step names under `key:`, the action's under `goal:`, so a named key never reads another step's answer
        string key;
        if (Key is { IsInitialized: true })
        {
            // The handler USES the key — the door, not Peek: an authored template key ("user-%id%") renders per
            // run here; Peek would hand the literal holes and every user would share one entry.
            // What it holds first, then that as a text: null is the setting for it, and with none, or when the read answers
            // 404, the key is empty; any other failure is a key that is there and can't be read (a secret is no text). Read
            // off a copy, which stops nothing: why it can't be read is said here, in the cache's own words.
            var written = Key.Copy();
            var named = context.Ok(await written.Value());
            var text = !written.Success ? null
                : named.Peek().IsNull ? await Key.Value() : await named.Value<global::app.type.item.text.@this>();
            var error = written.Error ?? named.Error;
            if (error is { Status.IsNotFound: false })
                return context.Error(new global::app.error.@this("the cache key the step names can't be read",
                    "CacheKeyUnread", 400) { list = [error] });
            if (text?.IsTruthy() != true)
                return context.Error(new global::app.error.@this("the cache key the step names is empty: nothing is cached without one",
                    "CacheKeyEmpty", 400) { list = error == null ? [] : [error] });
            key = $"step:key:{text}";
        }
        else
        {
            var fingerprint = await action.Fingerprint(context);
            if (!fingerprint.Success) return fingerprint;
            key = $"step:goal:{fingerprint.Peek()}";
        }
        var cached = await context.App!.Cache.GetAsync(key);
        if (cached == null)
        {
            _key = key;
            _setting = new CacheSettings { DurationMs = (long)duration.Value.TotalMilliseconds, Sliding = sliding };
            return result;
        }
        var hit = cached.Copy();
        hit.Handled = true;
        return hit;
    }

    /// <summary>After an attempt: the success of the work it did is stored; a hit (the work skipped) stores
    /// nothing. An answer that stops more than the action (a return on its way out of further goals, a cancel) is what the
    /// work did to this run, and is not kept: kept, it would stop another run, or no longer stop it.</summary>
    public async Task<global::app.data.@this> End(global::app.data.@this result, actor.context.@this context)
    {
        if (_key == null || !result.Success || result.Returned || result.Handled) return result;
        // A lazy reference result (file/url/image) caches with its CONTENT in memory — a hit must not re-read
        // the source; that is the point of the cache. .Value() is the materialize door (idempotent).
        await result.Value();
        await context.App!.Cache.SetAsync(_key, result, _setting!);
        return result;
    }
}
