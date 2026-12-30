using Action = global::app.goal.step.action.@this;

namespace app.goal.setup.run;

/// <summary>
/// Setup running: the step it is at, and whether that step's work is marked where it was done. It lies on Setup's own
/// frame and on no other, so whatever finds it there on the nearest goal's frame is a step of Setup itself, never of a goal
/// that Setup, or an event, called.
/// </summary>
public sealed class @this
{
    private readonly global::app.goal.setup.@this _setup;
    // the steps whose work a database holds, as it was when the run began
    private readonly HashSet<string> _done;

    /// <summary>Setup running: the steps whose work a database holds are <paramref name="done"/>, and the others' marks are
    /// kept by <paramref name="setup"/>.</summary>
    internal @this(global::app.goal.setup.@this setup, HashSet<string> done)
    {
        _setup = setup;
        _done = done;
    }

    /// <summary>The step it is at; null before the first.</summary>
    internal Step? Step { get; private set; }

    /// <summary>What the step is known by: its text, and which one it is among the steps with that text.</summary>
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
        var place = new Dictionary<string, int>();
        foreach (var step in steps.Items())
        {
            if (context.CancellationToken.IsCancellationRequested) return context.Error(global::app.error.GoalError.Cancelled());
            var hash = step.Hash;
            var nth = place[hash] = place.GetValueOrDefault(hash) + 1;
            (Step, Key, IsMarked) = (step, $"{hash}:{nth}", false);
            if (_done.Contains(Key)) continue;
            var marked = await _setup.IsMarked(Key);
            if (!marked.Success) return marked;
            if (marked.ToBoolean()) continue;

            var answer = await step.Start(context);
            if (!answer.Success || answer.Exits && !answer.Returned) return answer;
            if (!IsMarked && await _setup.Mark(step, Key) is { Success: false } unmarked) return unmarked;
            if (answer.Returned) break;
        }
        return context.Ok();
    }
}
