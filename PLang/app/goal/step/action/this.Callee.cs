namespace app.goal.step.action;

// The goals an action calls: the goals its goal-typed properties name — whatever the action — then the goals the
// actions it holds call (a callback, a recovery) and the steps of its branch body.
public partial class @this
{
    /// <summary>The goals this action and every action it holds call, as their goal-typed properties name them
    /// now — each selected from the goal this action sits in. A %variable% name names none now.</summary>
    public async System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<global::app.goal.@this>> Callee(
        global::app.actor.context.@this context)
    {
        var callee = new System.Collections.Generic.List<global::app.goal.@this>();
        await foreach (var (_, found) in Called(context))
            if (found.Peek() is global::app.goal.@this goal) callee.Add(goal);
        return callee;
    }

    /// <summary>Each name this action, or an action it holds, calls a goal by, with what finding it answers now: the
    /// goal, or the error that says why there is none. A %variable% name names none now.</summary>
    internal async System.Collections.Generic.IAsyncEnumerable<(string Name, global::app.data.@this<global::app.goal.@this> Found)> Called(
        global::app.actor.context.@this context)
    {
        // each named goal, as written, selected from the goal this action sits in
        foreach (var property in Property)
            if (Declares(property) && property.Value is { HasVariable: false, RawText: { Length: > 0 } key })
                yield return (key, await context.App.goal.list.Find(key, Step?.Goal));

        foreach (var (_, action) in Action)
            await foreach (var called in action.Called(context)) yield return called;
        for (int i = 0; i < Child.Count; i++)
            foreach (var branch in Child[i].Code.Items())
                await foreach (var called in branch.Called(context)) yield return called;
    }

    /// <summary>True when this action, or an action it holds, calls a goal named only at run — a goal-typed
    /// property holding a %variable%, which <see cref="Callee"/> cannot name now.</summary>
    public async System.Threading.Tasks.Task<bool> IsDynamic(global::app.actor.context.@this context)
    {
        foreach (var property in Property)
            if (Declares(property) && property.Value is { HasVariable: true }) return true;

        foreach (var (_, action) in Action)
            if (await action.IsDynamic(context)) return true;
        for (int i = 0; i < Child.Count; i++)
            foreach (var branch in Child[i].Code.Items())
                if (await branch.IsDynamic(context)) return true;

        return false;
    }

    /// <summary>Whether starting this may run a goal, or an action one of its properties holds (a callback, a recovery): a
    /// goal by what its class declares, so a call whose goal isn't filled in yet is one too.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    internal bool IsCaller => (Module[Name]?.Property ?? Property).Any(property => property.Type.Is("goal")) || Action.Any();

    // Is the slot this row fills declared a goal — by the action's own catalog, whatever the row was written as.
    private bool Declares(global::app.type.property.@this property)
        => (Module[Name]?.Property[property.Name]?.Type ?? property.Type).Is("goal");
}
