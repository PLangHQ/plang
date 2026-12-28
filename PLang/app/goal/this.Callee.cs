namespace app.goal;

public partial class @this
{
    /// <summary>Every goal this goal reaches through its calls — the goals its actions call, the goals
    /// those call, and so on, each once, in the order first reached. This goal itself is never among them,
    /// even when a call leads back to it.</summary>
    public async System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<@this>> Callee(
        global::app.actor.context.@this context)
    {
        var reached = new System.Collections.Generic.List<@this>();
        var seen = new System.Collections.Generic.HashSet<@this>(System.Collections.Generic.ReferenceEqualityComparer.Instance) { this };
        var pending = new System.Collections.Generic.Queue<@this>();
        pending.Enqueue(this);

        while (pending.Count > 0)
            foreach (var step in pending.Dequeue().Step.Items())
                foreach (var action in step.Code.Items())
                    foreach (var goal in await action.Callee(context))
                        if (seen.Add(goal))
                        {
                            reached.Add(goal);
                            pending.Enqueue(goal);
                        }

        return reached;
    }

    /// <summary>The calls this file's own steps make — this goal's and its private goals' — to a goal that isn't
    /// there, each as the error finding it answers, naming the goal, the step and the name called. Its key is
    /// <c>GoalNotFound</c>, or <c>GoalNameClimbs</c> for a name with a <c>..</c>; a goal that is there but isn't built
    /// is no miss. A call that has no list it can be held to
    /// (<see cref="global::app.goal.step.action.@this.Unlisted"/>) always stops, so it is said too, under its own key.</summary>
    internal async System.Collections.Generic.IAsyncEnumerable<global::app.error.@this> Missed(global::app.actor.context.@this context)
    {
        foreach (var goal in (System.Collections.Generic.IEnumerable<@this>)[this, .. Child.Items()])
            foreach (var step in goal.Step.Items())
                foreach (var action in step.Code.Items())
                {
                    foreach (var error in action.Unlisted(context))
                        yield return new global::app.error.@this(
                            $"'{goal.Name}' in {goal.Path} step {step.Index}: {error.Message}", error.Key, error.Status);
                    await foreach (var (name, found) in action.Called(context))
                        if (found.Error is { Key: "GoalNotFound" or "GoalNameClimbs" } error)
                            yield return new global::app.error.@this(
                                $"'{goal.Name}' in {goal.Path} step {step.Index} calls {name}: {error.Message}", error.Key, error.Status);
                }
    }

    /// <summary>Whether this is a goal of another plang, run there over the link to it: none of this app's.</summary>
    internal virtual bool IsRemote => false;

    /// <summary>The goals this one stands for: itself; a pattern's are the goals it names in the app of
    /// <paramref name="context"/>, the one it was found in.</summary>
    internal virtual async System.Collections.Generic.IAsyncEnumerable<@this> Each(global::app.actor.context.@this context)
    {
        yield return this;
        await System.Threading.Tasks.Task.CompletedTask;
    }

    /// <summary>Whether <paramref name="name"/> is this goal's: its name, or its address (<c>/shop/ShowPrice</c>) whole or
    /// from one of its folders on (<c>shop/ShowPrice</c>). Asked of a goal already chosen, so nothing is looked up.</summary>
    internal bool IsNamed(string name)
        => string.Equals(Name, name, System.StringComparison.OrdinalIgnoreCase)
           || Address is { } address && (name.StartsWith('/')
               ? string.Equals(address, name, System.StringComparison.OrdinalIgnoreCase)
               : address.EndsWith("/" + name, System.StringComparison.OrdinalIgnoreCase));

    /// <summary>The private goals of this file that nothing reaches, each with the unreached goal of the file
    /// that calls it (<c>From</c>), when one does. A private goal is called only from its own file, so what
    /// reaches it is this goal — the file's public one — and what that calls. None when this is a private
    /// goal, and none while a call in the file has no list it can be held to: what that call may call isn't
    /// known.</summary>
    public async System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<(@this Goal, @this? From)>> Unreached(
        global::app.actor.context.@this context)
    {
        if (Parent != null) return [];
        foreach (var goal in (System.Collections.Generic.IEnumerable<@this>)[this, .. Child.Items()])
            foreach (var step in goal.Step.Items())
                foreach (var action in step.Code.Items())
                    if (action.Unlisted(context).Any()) return [];

        var reached = await Callee(context);
        var dead = Child.Items().Where(sub => !reached.Any(goal => ReferenceEquals(goal, sub))).ToList();
        var calls = new System.Collections.Generic.List<(@this Goal, System.Collections.Generic.IReadOnlyList<@this> Callee)>();
        foreach (var goal in dead) calls.Add((goal, await goal.Callee(context)));
        return dead.Select(goal => (goal, calls.FirstOrDefault(other => !ReferenceEquals(other.Goal, goal)
                && other.Callee.Any(g => ReferenceEquals(g, goal))).Goal)).ToList();
    }
}
