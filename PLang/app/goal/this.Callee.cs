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
    /// is no miss.</summary>
    internal async System.Collections.Generic.IAsyncEnumerable<global::app.error.@this> Missed(global::app.actor.context.@this context)
    {
        foreach (var goal in (System.Collections.Generic.IEnumerable<@this>)[this, .. Child.Items()])
            foreach (var step in goal.Step.Items())
                foreach (var action in step.Code.Items())
                    await foreach (var (name, found) in action.Called(context))
                        if (found.Error is { Key: "GoalNotFound" or "GoalNameClimbs" } error)
                            yield return new global::app.error.@this(
                                $"'{goal.Name}' in {goal.Path} step {step.Index} calls {name}: {error.Message}", error.Key, error.Status);
    }

    /// <summary>The private goals of this file that nothing reaches, each with the unreached goal of the file
    /// that calls it (<c>From</c>), when one does. A private goal is called only from its own file, so what
    /// reaches it is this goal — the file's public one — and what that calls. None when this is a private
    /// goal, and none when a call in the file names its goal only at run: that call could name any goal of
    /// the file.</summary>
    public async System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<(@this Goal, @this? From)>> Unreached(
        global::app.actor.context.@this context)
    {
        if (Parent != null) return [];
        foreach (var goal in (System.Collections.Generic.IEnumerable<@this>)[this, .. Child.Items()])
            foreach (var step in goal.Step.Items())
                foreach (var action in step.Code.Items())
                    if (await action.IsDynamic(context)) return [];

        var reached = await Callee(context);
        var dead = Child.Items().Where(sub => !reached.Any(goal => ReferenceEquals(goal, sub))).ToList();
        var calls = new System.Collections.Generic.List<(@this Goal, System.Collections.Generic.IReadOnlyList<@this> Callee)>();
        foreach (var goal in dead) calls.Add((goal, await goal.Callee(context)));
        return dead.Select(goal => (goal, calls.FirstOrDefault(other => !ReferenceEquals(other.Goal, goal)
                && other.Callee.Any(g => ReferenceEquals(g, goal))).Goal)).ToList();
    }
}
