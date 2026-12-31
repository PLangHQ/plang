using Action = app.goal.step.action.@this;

namespace app.module.on;

/// <summary>
/// <c>on.error</c> — a clause of the action before it: what answers when that action fails. Bound on its error
/// outcome, which fires after the attempt; several clauses answer in the order written, and the first whose
/// filters (Status, Key, Message) match takes the failure — the others never see it. It retries (each retry a
/// fresh attempt), runs its <see cref="Recovery"/>, or ignores — ordered by Order (RetryFirst default, GoalFirst
/// runs the recovery before retrying). The class is <c>OnError</c>, not <c>Error</c>: every action carries a
/// generated <c>Error</c> member, and a member can't share its class's name.
/// </summary>
[Action("error", Cacheable = false)]
public partial class OnError : IContext, IClause, IAction
{
    /// <summary>The status the failure must have — <c>on error status 404</c>; matched by its code.</summary>
    public partial global::app.data.@this<global::app.type.item.status.@this>? Status { get; init; }
    /// <summary>The key the failure must have — <c>on error key "NotFound"</c>, or in other words, <c>ignore if not
    /// found</c>.</summary>
    [global::app.Attributes.Implied]
    public partial global::app.data.@this<global::app.type.item.text.@this>? Key { get; init; }
    public partial global::app.data.@this<global::app.type.item.text.@this>? Message { get; init; }
    public partial global::app.data.@this<global::app.type.item.number.@this>? RetryCount { get; init; }
    /// <summary>How long the retries take in all — spread evenly between them.</summary>
    public partial global::app.data.@this<global::app.type.item.duration.@this>? RetryOver { get; init; }
    public partial global::app.data.@this<global::app.type.item.choice.@this<ErrorOrder>>? Order { get; init; }
    [Default(false)]
    public partial global::app.data.@this<global::app.type.item.@bool.@this> Ignore { get; init; }
    /// <summary>The actions that run to recover — the body of the clause (a goal call, a set).</summary>
    public partial global::app.data.@this<global::app.goal.step.action.list.@this>? Recovery { get; init; }

    public Task<global::app.data.@this> Start() => Task.FromResult(Context.Ok());

    /// <summary>An on.error must DO something when it takes the failure — retry, recover, or carry on.
    /// A clause with none (an empty on.error, or one that only filters) does nothing. The common mis-build
    /// is the recovery hoisted to a top-level action AFTER the clause instead of inside Recovery; refusing
    /// the empty clause makes the retry nest it. A retry or an ignore that a %variable% holds does something, and only
    /// the run knows what; one written in the step is judged by what it says: a count of 0 or a false does
    /// nothing.</summary>
    public async Task<global::app.error.@this?> Validate()
    {
        bool hasRecovery = await Recovery.Value() is { CountRaw: > 0 };
        bool hasRetry = RetryCount.HasVariable || await RetryCount.Value() is { } retries && retries.ToInt32() > 0;
        bool carriesOn = Ignore.HasVariable || (await Ignore.Value())?.IsTruthy() == true;
        if (!hasRecovery && !hasRetry && !carriesOn)
            return new global::app.error.@this(
                "on.error does nothing: its recovery goes inside Recovery=[...], not as an action after it",
                "OnErrorDoesNothing", 400);
        return null;
    }

    public global::app.@event.clause.@this? Event(Action clause, global::app.type.item.@this item, string name, global::app.@event.When when)
        => string.Equals(name, "error", StringComparison.OrdinalIgnoreCase) && when == global::app.@event.When.before
            ? new(item, name, when, clause, (handler, action, failed, context) => ((OnError)handler).Catch(action, failed, context))
            : null;

    public void Bind(Action clause, global::app.@event.on.@this on)
        => on.Add(Event(clause, on.item!, "error", global::app.@event.When.before)!);

    /// <summary>This clause's answer to <paramref name="action"/>'s failure: the failure itself, handed back, when
    /// its filters don't match (the next clause gets its turn); otherwise its own answer — ordered by Order — of
    /// its retry, its recovery, its ignore, or the error as it stands.</summary>
    public async Task<global::app.data.@this> Catch(Action action, global::app.data.@this failed, actor.context.@this context)
    {
        if (failed.Error is not { } error || !await Matches(error)) return failed;

        // The failing frame is LIVE and it is this clause's caller: the error outcome fires inside the frame the
        // action pushed for its whole run, so the frame that recorded the error is the one the clause's stands under.
        // Marking it Handled is what takes the error out of play for %!error%.
        var call = context.call.Current?.Caller;

        // every option before anything is tried: one that can't be read leaves nothing half done
        var order = (await Order.Value()) ?? ErrorOrder.RetryFirst;
        var recovery = await Recovery.Value();
        var retries = await RetryCount.Value();
        var over = await RetryOver.Value();
        var ignore = (await Ignore.Value())?.IsTruthy() == true;
        bool hasRecovery = recovery != null && recovery.CountRaw > 0;

        if (order == ErrorOrder.GoalFirst)
        {
            // Fix, then retry: the handler goal runs first, then the step retries (RetryCount
            // times); a retry that succeeds is the answer. One that still fails falls through, as
            // in RetryFirst: the handler's own success stands, then Ignore. A handler that fails
            // still lets the retry run — the failure may not have needed its fix (a transient one)
            // — and its error joins the list.
            global::app.data.@this? recoveryResult = null;
            if (hasRecovery)
            {
                recoveryResult = await Recover(recovery!, context);
                if (!recoveryResult.Success) Chain(failed.Error!, recoveryResult.Error!);
                // a return on its way out of the goal: there is nothing left to retry for
                else if (recoveryResult.Returned)
                {
                    if (call != null) call.Handled = true;
                    return recoveryResult;
                }
            }
            var retryResult = await Retry(action, retries, over, context);
            if (retryResult?.Success == true)
            {
                if (call != null) call.Handled = true;
                return retryResult;
            }
            if (recoveryResult is { Success: true })
            {
                if (call != null) call.Handled = true;
                return recoveryResult;
            }
        }
        else
        {
            var retryResult = await Retry(action, retries, over, context);
            if (retryResult?.Success == true) return retryResult;
            if (hasRecovery)
            {
                var recoveryResult = await Recover(recovery!, context);
                if (recoveryResult.Success)
                {
                    if (call != null) call.Handled = true;
                    return recoveryResult;
                }
                Chain(failed.Error!, recoveryResult.Error!);
            }
        }

        // Ignore is the final fallback — after retry and recovery are exhausted. The error
        // stays in the audit; the frame is marked handled, and the ignore is visible under --debug.
        if (ignore)
        {
            if (call != null) call.Handled = true;
            await (context.App.debug?.Write(
                $"on.error: ignored error {failed.Error?.Key}: {failed.Error?.Message}", context) ?? Task.CompletedTask);
            return context.Ok();
        }

        // Taken but not recovered: the error stands, answered by THIS clause — a Data of its own, so the outcome
        // knows it was taken and no later clause sees it.
        return context.Error(failed.Error!);
    }

    // What the recovery answers, run with a %!data% of its own: first what the failed action found, so a retry after it
    // finds the same.
    private async Task<global::app.data.@this> Recover(global::app.goal.step.action.list.@this recovery, actor.context.@this context)
    {
        var data = await context.Variable.Get("!data");
        await using var frame = context.call.Push([data.Copy("!data")], await context.call.Setting());
        return await recovery.Start(context);
    }

    /// <summary>The recovery's failure joins the original error's list — unless the recovery re-raised
    /// that same error (<c>throw %!error%</c>), which is the error itself, not a cause of it.</summary>
    private void Chain(global::app.error.@this original, global::app.error.@this recovery)
    {
        if (!ReferenceEquals(original, recovery)) original.list.Add(recovery);
    }

    /// <summary>
    /// Whether this clause takes <paramref name="error"/>: every filter the step gave (Status, Key, Message) matches it.
    /// A clause with no filter takes every error; a filter that was given and reads to no value (its variable holds
    /// nothing, an empty text, or what is no status) matches none.
    /// </summary>
    private async Task<bool> Matches(global::app.error.@this error)
    {
        if (Status is { IsInitialized: true }
            && (await Status.Value() is not { IsNull: false } status || !status.Equals(error.Status))) return false;
        if (Key is { IsInitialized: true }
            && (await Key.Value() is not { IsNull: false } key || !key.Equals(error.Key))) return false;
        if (Message is { IsInitialized: true }
            && (await Message.Value() is not { IsNull: false } message || !message.IsTruthy()
                || !error.Message.Contains(message.ToString()!, StringComparison.OrdinalIgnoreCase))) return false;
        return true;
    }

    /// <summary>Retries the action <paramref name="retries"/> times — each a fresh attempt — spread over
    /// <paramref name="over"/>. Answers the first success, or the last attempt's failure; null when no retry is
    /// configured.</summary>
    private async Task<global::app.data.@this?> Retry(Action action, global::app.type.item.number.@this? retries,
        global::app.type.item.duration.@this? over, actor.context.@this context)
    {
        if (retries == null) return null;
        int count = retries.ToInt32();
        if (count <= 0) return null;

        System.TimeSpan pause = over is { IsNull: false } ? (System.TimeSpan)over / count : System.TimeSpan.Zero;

        // an attempt is the action's, so it runs in the action's call; this clause's is current again as this returns
        if (context.call.Current?.Caller is { } call) context.call.Stand(call);

        global::app.data.@this? last = null;
        for (int attempt = 0; attempt < count; attempt++)
        {
            if (pause > System.TimeSpan.Zero) await Task.Delay(pause, context.CancellationToken);
            last = await action.Attempt(context);
            if (last.Success) return last;
        }
        return last;
    }
}
