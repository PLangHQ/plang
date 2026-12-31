using app;
using app.actor.context;

namespace app.module.goal;

/// <summary>
/// Calls a named goal, optionally on a different actor. The goal is selected through the goal
/// collection as seen from the goal this call sits in; each parameter binds as a variable in the
/// context the goal runs under.
/// </summary>
[Action("call")]
public partial class Call : IContext
{
    /// <summary>The goal to call, made from its name — a bare one (a child or a goal in the caller's folder), a
    /// slash-qualified one (<c>BuildGoal/Start</c>), an app-absolute one
    /// (<c>/system/builder/EmitBuildEvent</c>), or a %variable% that holds one — selected as seen from the
    /// goal this call sits in.</summary>
    public partial data.@this<global::app.goal.@this> Name { get; init; }

    /// <summary>The goals this step may call, each by its name as <see cref="Name"/> is written, or a folder of them
    /// (<c>/shop/*</c>). Written in the step, never in a variable. The name picks from them, and a step that has them is
    /// always held to them; one whose goal is named by a %variable% needs them. Names, never goals: a goal is found when
    /// the step runs, and the <c>.pr</c> keeps what the step wrote.</summary>
    public partial data.@this<global::app.type.item.list.@this<global::app.type.item.text.@this>>? Allow { get; init; }

    /// <summary>The parameters — one named, typed row each, bound as a variable of that name in the
    /// called goal.</summary>
    [global::app.Attributes.Records]
    public partial data.@this<global::app.type.item.list.@this>? Parameter { get; init; }

    /// <summary>
    /// The actor to run the goal on, by name. If null, runs on the current context.
    /// </summary>
    public partial data.@this<global::app.type.item.choice.@this<actor.Name>>? Actor { get; init; }

    /// <summary>Runs on its own (<c>call X in parallel</c>): the call answers a <c>task</c> at once and the step goes
    /// on; the task is waited for, cancelled or left alone later. A failure nobody waits for goes to its actor's error
    /// channel. Left out, the call runs to its end. A single call has nothing to cap: its <c>cpu</c> caps the tool
    /// calls an llm makes side by side.</summary>
    public partial data.@this<global::app.type.item.parallel.@this>? Parallel { get; init; }

    /// <summary>Build-time: the parameters are named rows, read as <see cref="Start"/> reads them. A %variable% known
    /// only at run is the run's to read.</summary>
    public async Task<global::app.error.@this?> Validate()
    {
        var given = await Parameter.Follow(Context);
        if (!given.IsInitialized || !given.Success || await given.Value() is not { IsNull: false } value) return null;
        return Unnamed(value);
    }

    // Why the parameters bind nothing, or null when each is a named row: a value that is no rows at all (a module by
    // its %!…% path) or a row with no name binds nothing, so the call is refused saying the form.
    private global::app.error.@this? Unnamed(global::app.type.item.@this value)
    {
        if (value.Rows(Context) is { } rows && rows.All(row => row.Name.Length > 0)) return null;
        // as the step wrote it: what a variable holds is nothing to show
        var text = Parameter!.Peek().ToString();
        return new global::app.error.@this(
            $"Parameter takes a list of named arguments — write each argument as the step names it, [{{<the name before =>: {text}}}]: {text} alone is one value with no name, which binds nothing",
            "ParameterUnnamed", 400);
    }

    public async Task<data.@this> Start()
    {
        // A name written out in a step with no list selects its goal, as seen from the goal this call sits in; any
        // other is held to the step's list. A call composed with its goal (an event's) had it picked where it was bound.
        var name = __action != null && Name.Peek() is not global::app.goal.@this
            && (Allow is { IsInitialized: true } || Name.HasVariable)
            ? await __action.Pick(Context, Context.App.goal.list, __action.Step?.Goal) : Name;
        return await name.Use(async goal =>
        {
            // the actor named runs it; none named, this one — to its end, or in parallel as one of its tasks, in a
            // context of its own whose first frame keeps every write the task makes and reads through to the frame
            // this call is in, then this context's memory
            var parallel = (await Parallel.Value())?.IsTruthy() == true;
            var from = Context.call.Current;
            return await Context.App.actor.list.Use(Actor, Context, async runs =>
            {
                // the parameters are settled now, in the caller — a call in parallel too: settled later, in its task,
                // they would be whatever the caller's variables hold by then (of two calls in a row, both would run
                // with the second's)
                var bound = new List<data.@this>();
                if (await Bind(runs, bound) is { } failed) return failed;
                return parallel
                    ? Context.Ok(runs.Actor.Task.Start(goal, async token =>
                    {
                        using var child = Context.Child(runs.Actor, token);
                        await using (child.call.Isolate(null, await child.call.Setting(), caller: from))
                            return await goal.Start(child, bound);
                    }))
                    : await goal.Start(runs, bound);
            });
        });
    }

    // The call's parameters, settled in the caller, into `bound`; the failure that stops the call, or null.
    private async Task<data.@this?> Bind(global::app.actor.context.@this execContext, List<data.@this> bound)
    {
        // The parameters are the variables the goal's frame is born with: they are the callee's for as long as it
        // runs and gone when it returns; any other write the callee makes reaches its memory as it would without
        // the call. Each parameter is settled in the caller and binds under its name.
        // A row is "this value unless the invocation supplied one", a null as any value: a runner that
        // forks (a tool invocation) runs this call inside a frame born with the parameters it supplies,
        // and a supplied name wins.
        // Each parameter binds as its own Data: `place=%city%` is the caller's %city% as it is now, and the
        // shared row never enters the callee's variables. The list loads on this run's own copy, never the row.
        // The parameters are named rows: the written list's, or a dict's entries when they are given as one value
        // at run (`Parameter=%asked.parameters%`) — read as what the reference names, never converted to a list.
        // a null holds no parameters: it binds nothing, as none written does
        if (Parameter == null) return null;
        // the caller is where the parameters were written, which another context's call is made from too (a web server's
        // `on start`); a list C# made says none: it is this call's
        var caller = Parameter.Context ?? Context;
        var given = await Parameter.Follow(caller);
        var parameters = await given.Value();
        if (!given.Success) return given;
        if (parameters is null or { IsNull: true }) return null;
        if (Unnamed(parameters) is { } unnamed) return Context.Error(unnamed);
        foreach (var parameter in parameters.Rows(caller)!)
        {
            if (execContext.Variable.Supplies(__action, parameter.Name)) continue;
            // A parameter is read where it is written, in the caller, as a set reads its value: a reference
            // (`goal=%goal%`) binds what it names now, unread; a template (`name="%first% %last%"`) renders
            // here, with the caller's variables. A field a schema has that wasn't sent gives the callee the name
            // with its type and no value; a value that can't be read (a field that isn't there, a template naming
            // an unset variable, a variable holding a failure) fails the call, in the caller.
            var settled = await parameter.Settle();
            if (!settled.Success) return settled;
            bound.Add(settled.Copy(parameter.Name));
        }
        return null;
    }
}
