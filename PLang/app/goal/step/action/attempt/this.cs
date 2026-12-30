namespace app.goal.step.action.attempt;

/// <summary>
/// One attempt of an action: the clauses it runs with, the ones an actor's events hold and the action's own alike. It
/// begins them in the order they were given, the first outermost, and ends those that began, the last one first,
/// whatever happened between. A retry is another attempt.
/// </summary>
internal sealed class @this(global::app.goal.step.action.@this action)
{
    // each clause: the program's action, and the handler made of it for this attempt
    private readonly List<(global::app.goal.step.action.@this Clause, IClause Handler)> _clause = [];

    // those that began and have not ended, the last one on top
    private readonly Stack<IClause> _begun = new();

    /// <summary>Takes <paramref name="clause"/>, run by <paramref name="handler"/>: it begins after the ones already here,
    /// inside them.</summary>
    internal void Add(global::app.goal.step.action.@this clause, IClause handler) => _clause.Add((clause, handler));

    /// <summary>Begins each clause on <paramref name="result"/>, in a call of its own under the action's. One that fails,
    /// or answers in the action's place (a cache hit), is the answer, and those after it never begin.</summary>
    internal async Task<global::app.data.@this> Begin(global::app.data.@this result, global::app.actor.context.@this context)
    {
        try
        {
            var setting = await context.call.Setting();
            foreach (var (clause, handler) in _clause)
            {
                await using var call = clause.Frame(context.call, setting, context.Variable);
                result = await handler.Begin(action, result, context);
                if (!result.Success) return result;
                _begun.Push(handler);
                if (result.Handled) return result;
            }
            return result;
        }
        catch (global::app.error.AppException ex) { return context.Error(ex.Error); }
        catch (Exception ex) when (ex is not (OutOfMemoryException or StackOverflowException))
        {
            _cut = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex);
            return context.Error(global::app.error.@this.FromException(ex));
        }
    }

    // what cut the attempt short, thrown as a clause began or ended: End throws it on, once every clause has ended
    private System.Runtime.ExceptionServices.ExceptionDispatchInfo? _cut;

    /// <summary>Ends each clause that began on <paramref name="result"/>, what the attempt answered; answers the result as
    /// they leave it. A cut from outside, thrown as one of them began or ended, goes on up once all have ended, unless one
    /// further out answers for it: its own deadline is what cut the attempt.</summary>
    internal async Task<global::app.data.@this> End(global::app.data.@this result, global::app.actor.context.@this context)
    {
        while (_begun.TryPop(out var clause))
        {
            try
            {
                var answer = await clause.End(result, context);
                if (!ReferenceEquals(answer, result)) _cut = null;
                result = answer;
            }
            // the clause's own failure: the answer, or one more error of the failure that stands
            catch (global::app.error.AppException ex)
            {
                if (result.Error is not { } failure) result = context.Error(ex.Error);
                else if (!ReferenceEquals(ex.Error, failure)) failure.list.Add(ex.Error);
            }
            catch (Exception ex) when (ex is not (OutOfMemoryException or StackOverflowException))
            {
                _cut = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex);
                // what was cut is no answer: the clauses further out end on a failure
                if (result.Success) result = context.Error(global::app.error.@this.FromException(ex));
            }
        }
        _cut?.Throw();
        return result;
    }
}
