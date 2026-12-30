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
            if (found.Peek() is global::app.goal.@this goal)
                await foreach (var each in goal.Each(found.Context)) callee.Add(each);
        return callee;
    }

    /// <summary>Each name this action, or an action it holds, calls a goal by, with what finding it answers now: the
    /// goal, or the error that says why there is none. A name on the list of goals a call may call is one; a %variable%
    /// name names none now.</summary>
    internal async System.Collections.Generic.IAsyncEnumerable<(string Name, global::app.data.@this<global::app.goal.@this> Found)> Called(
        global::app.actor.context.@this context)
    {
        // each named goal, as written, selected from the goal this action sits in
        foreach (var property in Property)
        {
            if (!Declares(property) || Written(property, context) is not { Length: > 0 } key) continue;
            var found = await context.App.goal.list.Find(key, Step?.Goal);
            // one picked from the app's goals by its key is also found by its address, a private one's too (`/start#show`)
            if (!found.Success && Keyed(property, context) != null && await context.App.goal.Get(key, context) is { Success: true } addressed)
                found = addressed;
            yield return (key, found);
        }
        await foreach (var allowed in Allowed(context, context.App.goal.list, Step?.Goal)) yield return allowed;

        foreach (var (_, action) in Action)
            await foreach (var called in action.Called(context)) yield return called;
        for (int i = 0; i < Child.Count; i++)
            foreach (var branch in Child[i].Code.Items())
                await foreach (var called in branch.Called(context)) yield return called;
    }

    /// <summary>Each name on this action's own list of the goals it may call, as the step wrote it, with what finding it
    /// in <paramref name="goals"/> from <paramref name="caller"/> answers now — a goal, a pattern of goals for a name with
    /// a wildcard, or the error that says why there is none. None when it has no list, or one that holds a variable
    /// (<see cref="Unlisted"/>), which is never read.</summary>
    internal async System.Collections.Generic.IAsyncEnumerable<(string Name, global::app.data.@this<global::app.goal.@this> Found)> Allowed(
        global::app.actor.context.@this context, global::app.goal.list.@this goals, global::app.goal.@this? caller)
    {
        if (Allow is not { } allow || allow.Variable(context).Any()) yield break;
        // each row read through its door: a .pr's row is a slice until then. One name written alone is a list of one
        var data = allow.Data(context);
        foreach (var row in (await data.Value()).Rows(context) ?? [data])
            if ((await row.Value()).ToString() is { Length: > 0 } name)
                yield return (name, await goals.Find(name, caller));
    }

    /// <summary>Why this action, or an action it holds, has no list its call can be held to: what names the goal isn't
    /// written out in the step and the step lists no goals, or the list holds a variable. Such a call always stops, and
    /// <see cref="Callee"/> cannot name what it calls. None for a call that can be held to its list, or needs none, nor
    /// for one that may turn out to need none when the step runs (<c>%container.goal["Question"]%</c>, a goal of another
    /// plang): <see cref="Pick"/> asks what stands there.</summary>
    internal System.Collections.Generic.IEnumerable<global::app.error.@this> Unlisted(global::app.actor.context.@this context)
    {
        foreach (var property in Property)
        {
            if (!Declares(property)) continue;
            if (Keyed(property, context) is { IsParent: true } && Written(property, context) == null)
                yield return NotWritten(property, "the parent's", "%!app.parent.goal[\"Claude\"]%");
            else if (Allow?.Variable(context).FirstOrDefault() is { } variable)
                yield return new global::app.error.@this(
                    $"the goals after `allow` are written in the step: {variable.Text} is a variable, so whoever fills it could choose which goals may be called. Write their names, or a folder of them (`allow ShowPrice, /shop/*`)",
                    "AllowNotWritten", 400);
            else if (Allow == null && Written(property, context) == null
                     && Keyed(property, context) is not { IsParent: null, Key.HasVariable: false })
                yield return Unallowed(property);
        }

        foreach (var (_, action) in Action)
            foreach (var unlisted in action.Unlisted(context)) yield return unlisted;
        for (int i = 0; i < Child.Count; i++)
            foreach (var branch in Child[i].Code.Items())
                foreach (var unlisted in branch.Unlisted(context)) yield return unlisted;
    }

    // The refusal of a call that picks a goal of another plang (whose, and how the step writes it) by a variable.
    private global::app.error.@this NotWritten(global::app.type.property.@this property, string whose, string example)
        => new($"{property.Value?.RawText} picks a goal of {whose} by a variable, and `allow` lists only this app's goals: write the goal's name in the step (`{example}`)",
            "ParentGoalNotWritten", 400);

    // The refusal of a call whose goal is known only when the step runs, in a step that lists none.
    private global::app.error.@this Unallowed(global::app.type.property.@this property)
        => new($"which goal {property.Value?.RawText} calls is known only when the step runs, so the step says which goals it may call: add `allow` and their names, or a folder of them (`call {property.Value?.RawText}, allow ShowPrice, /shop/*`)",
            "AllowMissing", 400);

    /// <summary>The goal this action calls: with a list, the first goal on it the name is a name of, or, when the name
    /// holds a goal, that goal itself; with none, the one the step's own words name. The name is read once, in
    /// <paramref name="context"/>, as the text or the goal it is, so a text looks up no goal but those on the list, each
    /// found in <paramref name="goals"/> from <paramref name="caller"/>, and what is found there is what runs. A name that
    /// can't be read answers why first; then a call with no list it can be held to (<see cref="Unlisted"/>).</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this<global::app.goal.@this>> Pick(
        global::app.actor.context.@this context, global::app.goal.list.@this goals, global::app.goal.@this? caller)
    {
        if (Property.FirstOrDefault(Declares) is not { Value: { } item } property)
            return context.Error<global::app.goal.@this>(new global::app.error.@this($"{Module}.{Name} names no goal to call", "GoalNotNamed", 400));
        // one of the app's goals picked by a key (`%!app.goal[%name%]%`) is the key's name: read as written, it would look
        // up any goal of the app, and answer whether it is there
        var picked = Keyed(property, context);
        if (picked is { IsParent: false } keyed && (Allow != null || keyed.Key.HasVariable)) item = keyed.Key;
        // a name written with a variable in it (`Show%suffix%`) is a text: read as the goal it is declared, it would look
        // for one
        else if (item is { IsVariable: false, HasVariable: true, RawText: { } text })
            item = Text(text, item.Type.Template, item.Variable, context);
        var data = new global::app.data.@this("name", item, context: context);
        var value = await data.Value();
        if (!data.Success || data.Exits) return global::app.data.@this<global::app.goal.@this>.From(data);
        var goal = value as global::app.goal.@this;
        // whose goal such a path picks is what stands there: another plang's is called by the name the step writes, and
        // needs no list; anything else there (json somebody sent, of the same shape) is as any variable's
        if (picked is { IsParent: null, Key.HasVariable: true } && goal is { IsRemote: true })
            return context.Error<global::app.goal.@this>(NotWritten(property, "another plang's", "%container.goal[\"Question\"]%"));
        if (Unlisted(context).FirstOrDefault() is { } unlisted) return context.Error<global::app.goal.@this>(unlisted);
        if (Allow == null && picked is { IsParent: null } && goal is not { IsRemote: true })
            return context.Error<global::app.goal.@this>(Unallowed(property));

        // a value that is neither a goal nor a name says so as it is made one
        var name = (value as global::app.type.item.text.@this)?.Clr<string>();
        if (goal == null && name == null) return context.Ok(value).As<global::app.goal.@this>();
        if (Allow == null) return goal != null ? context.Ok(goal) : await goals.Find(name!, caller);

        var allow = new System.Collections.Generic.List<string>();
        await foreach (var (allowed, found) in Allowed(context, goals, caller))
        {
            allow.Add(allowed);
            if (found.Peek() is global::app.goal.@this listed)
            {
                await foreach (var each in listed.Each(found.Context))
                    if (goal != null ? ReferenceEquals(each, goal) : each.IsNamed(name!)) return context.Ok(each);
            }
            // the one the name picks isn't there, or can't be read: its own error is the answer
            else if (name != null && (string.Equals(allowed, name, System.StringComparison.OrdinalIgnoreCase)
                         || allowed.EndsWith("/" + name, System.StringComparison.OrdinalIgnoreCase)))
                return found;
        }
        return context.Error<global::app.goal.@this>(new global::app.error.@this(
            $"'{goal?.Name ?? value.ToString()}' isn't one of the goals the step may call: it allows {string.Join(", ", allow)}",
            "GoalNotAllowed", 403));
    }

    /// <summary>Runs this goal call, held by a step (an event's, a route's, a web server's <c>on start</c>), in
    /// <paramref name="context"/>: <paramref name="goal"/> is the one it calls, as <see cref="Pick"/> found it, and all else
    /// the step gave it (its parameters, its actor, whether it runs on its own) is read in <paramref name="caller"/>. One
    /// whose goal wasn't found answers why.</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this> Start(global::app.data.@this<global::app.goal.@this> goal,
        global::app.actor.context.@this caller, global::app.actor.context.@this context)
    {
        if (!goal.Success || goal.Exits) return goal;
        var (handler, unbound) = await Bind(caller);
        if (unbound != null) return context.Error(unbound);
        if (handler is not global::app.module.goal.Call call)
            return context.Error(new global::app.error.@this($"{Module}.{Name} is no goal call", "GoalNotNamed", 400));
        return await new composed.@this(new global::app.module.goal.Call(context)
        {
            Name = goal,
            Parameter = call.Parameter,
            Actor = call.Actor,
            Parallel = call.Parallel,
        }, context).Start(context);
    }

    // The list of goals the step may call, on an action that calls one; null when it has none.
    private global::app.type.property.@this? Allow
        => this["Allow"] is { Value.IsNull: false } allow && Property.Any(Declares) ? allow : null;

    // The name of the goal, when the step's own words say it: a text with no variable in it, or the key of one of the
    // app's goals (`%!app.goal["Show"]%`); empty for a goal of the parent's (`%!app.parent.goal["Claude"]%`), which is
    // written out too and is none of this app's. Null when a variable says it: asked of the variable's hops, since the
    // value of any other path may come from outside.
    private string? Written(global::app.type.property.@this property, global::app.actor.context.@this context)
    {
        if (!property.Variable(context).Any()) return property.Value?.RawText ?? "";
        if (Keyed(property, context) is not { IsParent: { } isParent } keyed || keyed.Key.HasVariable) return null;
        return isParent ? "" : keyed.Key.ToString();
    }

    // The key a variable picks a goal by: one of the app's (`%!app.goal[…]%`), one of its parent's
    // (`%!app.parent.goal[…]%`), or one of whatever a variable holds (`%container.goal[…]%`), whose IsParent is null: only
    // the value there says. That path and nothing after the key; null for any other value. A key is a variable or a text,
    // and a text may have a variable in it (`["Show%s%"]`), as a name written alone may.
    private (global::app.type.item.@this Key, bool? IsParent)? Keyed(global::app.type.property.@this property,
        global::app.actor.context.@this context)
    {
        if (property.Value is not { IsVariable: true, Variable: [var variable] } value
            || variable.Code.Items().ToList() is not [.., global::app.type.item.variable.code.Property { IsBinding: false } member,
                global::app.type.item.variable.code.Index index]
            || !string.Equals(member.Name, "goal", System.StringComparison.OrdinalIgnoreCase)) return null;
        // the whole path up to the key, when it is one of the app's; null for one that starts in a variable
        var path = variable.Paths.ToList() is { Count: > 0 } paths && variable.Code.CountRaw == paths.Count + 1 ? paths[^1] : null;
        bool? isParent = string.Equals(path, "app.parent.goal", System.StringComparison.OrdinalIgnoreCase) ? true
            : string.Equals(path, "app.goal", System.StringComparison.OrdinalIgnoreCase) ? false : null;

        var key = index.Key;
        if (key is global::app.type.item.text.@this text
            && new global::app.type.item.variable.parser.@this(text.ToString(), context.App.type.list).Variable is { Count: > 0 } inside)
            key = Text(text.ToString(), value.Type.Template, inside, context);
        return (key, isParent);
    }

    // The text a name written with variables in it is, which its read fills in once.
    private global::app.type.item.text.@this Text(string text, global::app.type.item.template.kind.@this? template,
        IReadOnlyList<global::app.type.item.variable.@this> variable, global::app.actor.context.@this context)
        => new(text, context.App.type.list[typeof(global::app.type.item.text.@this)].Kinded(null, template), variable);

    /// <summary>Whether starting this may run a goal, or an action one of its properties holds (a callback, a recovery): a
    /// goal by what its class declares, so a call whose goal isn't filled in yet is one too.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    internal bool IsCaller => (Module[Name]?.Property ?? Property).Any(property => property.Type.Is("goal")) || Action.Any();

    // Is the slot this row fills declared a goal — by the action's own catalog, whatever the row was written as.
    private bool Declares(global::app.type.property.@this property)
        => (Module[Name]?.Property[property.Name]?.Type ?? property.Type).Is("goal");
}
