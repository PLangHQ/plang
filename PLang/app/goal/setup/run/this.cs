using Action = global::app.goal.step.action.@this;
using Source = global::app.module.db.source.@this;

namespace app.goal.setup.run;

/// <summary>
/// A setup running, the app's or a data source's: the step it is at, and whether that step's work is marked where it was
/// done. It lies on the setup goal's own frame and on no other, so whatever finds it there on the nearest goal's frame is a
/// step of that goal itself, never of a goal that it, or an event, called.
/// </summary>
public sealed class @this
{
    private readonly IMark _mark;

    /// <summary>The setup of <paramref name="source"/> running, whose marks <paramref name="mark"/> keeps.</summary>
    internal @this(IMark mark, Source source)
    {
        _mark = mark;
        Source = source;
    }

    /// <summary>The data source it sets up, which its steps are on.</summary>
    internal Source Source { get; }

    /// <summary>The step it is at; null before the first.</summary>
    internal Step? Step { get; private set; }

    /// <summary>What the step is known by: whose setup it is in, its text, and which one it is among the steps with that
    /// text.</summary>
    internal string Key { get; private set; } = "";

    /// <summary>Whether the step is marked where its work was done.</summary>
    internal bool IsMarked { get; private set; }

    /// <summary>The step's work is done, and its mark is saved with it.</summary>
    internal void Mark() => IsMarked = true;

    /// <summary>Whether <paramref name="action"/> is the last of its module in the step it is at, and runs once there: with
    /// it the module's work in the step is done. One that a loop runs isn't.</summary>
    internal bool Ends(Action? action)
        => action != null && Step?.Code.Items() is { } code
           && ReferenceEquals(code.LastOrDefault(each => each.Module.Name == action.Module.Name), action)
           && !code.Any(each => each.Body?.Items().Any(inner => ReferenceEquals(inner, action)) == true);

    /// <summary>Runs those of <paramref name="steps"/> that haven't run before, in order, each marked when its work is done.
    /// One that fails, or that waits for an answer, stops the run, and is the first to run the next time.</summary>
    internal async Task<data.@this> Start(global::app.goal.step.list.@this steps, actor.context.@this context)
    {
        foreach (var (step, key) in Keyed(steps))
        {
            if (context.CancellationToken.IsCancellationRequested) return context.Error(global::app.error.GoalError.Cancelled());
            (Step, Key, IsMarked) = (step, key, false);
            var marked = await _mark.Has(step, key);
            if (!marked.Success) return marked;
            if (marked.ToBoolean()) continue;

            var answer = await step.Start(context);
            if (!answer.Success || answer.Exits && !answer.Returned) return answer;
            if (!IsMarked && await _mark.Add(step, key) is { Success: false } unmarked) return unmarked;
            if (answer.Returned) break;
        }
        return context.Ok();
    }

    /// <summary>Whether all of <paramref name="steps"/> have run before.</summary>
    internal async Task<data.@this> IsDone(global::app.goal.step.list.@this steps)
    {
        foreach (var (step, key) in Keyed(steps))
            if (await _mark.Has(step, key) is var marked && (!marked.Success || !marked.ToBoolean())) return marked;
        return Source.App.actor.list.System.Context.Ok(true);
    }

    // The steps, each with its key. A data source's says so in it, since the app's Setup may have a step with the same words on
    // the same database.
    private IEnumerable<(Step Step, string Key)> Keyed(global::app.goal.step.list.@this steps)
    {
        var place = new Dictionary<string, int>();
        foreach (var step in steps.Items())
        {
            var hash = step.Hash;
            var nth = place[hash] = place.GetValueOrDefault(hash) + 1;
            yield return (step, Source.Setup == null ? $"{hash}:{nth}" : $"source:{hash}:{nth}");
        }
    }
}
