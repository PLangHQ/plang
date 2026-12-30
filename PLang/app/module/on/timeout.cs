using app.error;

namespace app.module.on;

/// <summary>
/// <c>on.timeout</c> — a clause of the action before it: each attempt has a deadline, <see cref="After"/> from
/// its start. Past it the attempt is cancelled and fails with Timeout (408) — an error the action's
/// <c>on.error</c> clauses catch like any other. A retry is a fresh attempt with a fresh deadline.
/// </summary>
[Action("timeout", Cacheable = false)]
public partial class OnTimeout : IContext, IClause, global::app.goal.step.action.attempt.IClause
{
    /// <summary>How long an attempt may run.</summary>
    [IsNotNull]
    public partial global::app.data.@this<global::app.type.item.duration.@this> After { get; init; }

    public Task<global::app.data.@this> Start() => Task.FromResult(Context.Ok());

    // before the start it is given to the action's attempt, which begins it and ends it
    public global::app.@event.clause.@this? Event(global::app.goal.step.action.@this clause, global::app.type.item.@this item,
        string name, global::app.@event.When when)
        => string.Equals(name, "start", StringComparison.OrdinalIgnoreCase) && when == global::app.@event.When.before
            ? new(item, name, when, clause, (handler, action, result, context) => action.Take(clause, (OnTimeout)handler, result, context))
            : null;

    public void Bind(global::app.goal.step.action.@this clause, global::app.@event.on.@this on)
        => on.Add(Event(clause, on.item!, "start", global::app.@event.When.before)!);

    // this attempt's deadline, how long it gave, and the token it was put over
    private CancellationTokenSource? _deadline;
    private System.TimeSpan _after;
    private CancellationToken _parent;

    /// <summary>Before an attempt starts: its deadline is pushed where cancellation lives — the context's — so
    /// everything the attempt runs reads it. What is no duration is the answer, and the attempt doesn't run.</summary>
    public Task<global::app.data.@this> Begin(global::app.goal.step.action.@this action, global::app.data.@this result,
        actor.context.@this context)
        => After.Use(duration =>
        {
            _after = duration;
            // The parent token is read BEFORE the push — after it, context.CancellationToken is our own.
            _parent = context.CancellationToken;
            _deadline = CancellationTokenSource.CreateLinkedTokenSource(_parent);
            _deadline.CancelAfter(_after);
            context.PushCancellation(_deadline);
            return Task.FromResult(result);
        });

    /// <summary>After an attempt: its deadline is popped; past it, the verdict is the deadline's — a result that
    /// arrives late is late, whether or not the work also failed.</summary>
    public Task<global::app.data.@this> End(global::app.data.@this result, actor.context.@this context)
    {
        context.PopCancellation();
        using var deadline = _deadline!;
        // Parent cancelled — the cancellation propagates up (not our timeout).
        if (_parent.IsCancellationRequested) throw new OperationCanceledException(_parent);
        if (!deadline.IsCancellationRequested) return Task.FromResult(result);
        return Task.FromResult(context.Error(new ServiceError($"Timed out after {_after}", "Timeout", 408)));
    }
}
