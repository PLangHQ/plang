namespace app.goal.step.action;

// The action finishes ITSELF at build. The walk is the node's, like Run and Validate: it binds its
// handler (typed views, nothing resolved), lets the handler judge and finish its own properties, then
// walks what it holds — the actions its properties hold, the steps of its branch body. The builder calls
// the chain and reacts to what comes back.
public partial class @this
{
    /// <summary>The actions this action's properties hold — a callback (<c>action</c>), a recovery
    /// (<c>list&lt;action&gt;</c>) — in property order, each with the property that holds it (the action itself its
    /// value when it stands alone there, a list's when it is a link of a chain). Program, walked like the branch body.</summary>
    internal System.Collections.Generic.IEnumerable<(global::app.type.property.@this Slot, @this Action)> Action
    {
        get
        {
            foreach (var property in Property)
                switch (property.Value)
                {
                    case @this action: yield return (property, action); break;
                    case list.@this actions: foreach (var action in actions.Items()) yield return (property, action); break;
                }
        }
    }

    /// <summary>Binds this action's handler and runs its build-time hooks — <c>Validate()</c>, then
    /// <c>Build()</c> — then does the same for every action it holds: one its properties hold (a callback,
    /// a recovery), the steps of its branch body. Null when nothing is wrong; otherwise one error naming
    /// this action, with each finding as a cause.
    /// <para>A handler's <c>Build()</c> result is published as <c>%!buildData%</c> — the handle the
    /// next action's <c>Build()</c> reads to see what it captures (build-scoped, so it never clobbers
    /// the runtime <c>%!data%</c> of the actor running the builder).</para></summary>
    public async System.Threading.Tasks.Task<global::app.error.@this?> Build(
        global::app.actor.context.@this context)
    {
        var causes = new System.Collections.Generic.List<global::app.error.@this>();

        var (handler, bindError) = await Bind(context);
        if (bindError != null)
            causes.Add(bindError);
        else if (handler is global::app.module.IClass @class)
        {
            // Each literal must be a value its slot can take — the build names the fix to the LLM.
            var declined = await @class.Parse();
            foreach (var decline in declined)
                causes.Add(new global::app.error.@this(
                    $"{decline.Message} Leave it out if the step does not name it — never emit \"\" as a placeholder.",
                    decline.Key, decline.Status));
            // The handler judges and finishes only values its slots could take.
            if (declined.Count == 0)
            {
                if (await @class.Validate() is { } complaint)
                    causes.Add(complaint);
                else
                {
                    var data = await @class.Build() ?? context.Ok();
                    if (!data.Success) causes.Add(data.Error ?? new global::app.error.@this("Build() failed", "BuildFailed", 400));
                    else await context.Variable.Set("!buildData", data);
                }
            }
        }

        // each held action in its slot: one standing alone where the slot starts it (any slot but one that binds) that
        // belongs to an action before it — a clause — runs on nothing; a list of actions is a chain, read as one
        var catalog = Module[Name]!;
        foreach (var (slot, action) in Action)
        {
            if (ReferenceEquals(slot.Value, action) && catalog.Property[slot.Name] is { Binds: false } declared && action.Belongs(null))
                causes.Add(new global::app.error.@this(
                    $"`{action.Module}.{action.Name}` held in `{Module}.{Name}.{declared.Name}` runs on nothing: a clause follows its action in a step or a Recovery, or is bound on a moment by `on.event`",
                    "ClauseOnNothing", 400));
            else if (await action.Build(context) is { } cause) causes.Add(cause);
        }
        for (int i = 0; i < Child.Count; i++)
            if (await Child[i].Code.Build(context) is { } branch) causes.Add(branch);

        if (causes.Count == 0) return null;
        return new global::app.error.@this(
            $"{Module}.{Name}: {string.Join("; ", causes.Select(c => c.Message))}", "BuildFailed", 400)
        {
            Action = this,
            list = causes,
        };
    }

    /// <summary>A build-time warning about this action — <paramref name="problem"/> written on the build's
    /// "builder" channel as <c>{action, key, message}</c>, naming the action; never a refusal. The one door a
    /// handler's <c>Build()</c> warns through.</summary>
    public async System.Threading.Tasks.Task Warn(global::app.error.@this problem, global::app.actor.context.@this context)
    {
        if (context.Actor.Channel.Get("builder") is { } builder)
            await builder.WriteAsync(context.Ok(new global::app.type.item.dict.@this(context.App.type.list[typeof(global::app.type.item.dict.@this)])
                .Set("action", $"{Module}.{Name}")
                .Set("key", problem.Key)
                .Set("message", problem.Message)));
    }

    /// <summary>Freezes the class's <c>[Default]</c> of every property this action does not set — and
    /// of every action it holds (its properties' actions, its branch body) — into its <c>Default</c> rows, so a
    /// built app runs the same on a later runtime that changes a default. Each value is born as the property's
    /// declared type (the slot's, as the formal reader types a value), not as the CLR value the attribute
    /// happens to hold.</summary>
    public void Freeze(global::app.actor.context.@this context)
    {
        foreach (var row in Unfrozen(context).ToList()) Default.Add(row);
        foreach (var (_, action) in Action) action.Freeze(context);
        for (int i = 0; i < Child.Count; i++)
            foreach (var action in Child[i].Code.Items()) action.Freeze(context);
    }

    /// <summary>The <c>Default</c> rows this action has still to freeze: the class's <c>[Default]</c> of each property
    /// it doesn't set and hasn't frozen, born as the property's declared type. What the build freezes and what the
    /// check before it counts as written are this one answer.</summary>
    internal IEnumerable<global::app.type.property.@this> Unfrozen(global::app.actor.context.@this context)
    {
        if (Module[Name] is not { } catalog) yield break;
        foreach (var property in catalog.Property)
            if (property.Default != null && this[property.Name] == null && Default[property.Name] == null)
                yield return new global::app.type.property.@this
                {
                    Name = property.Name.ToLowerInvariant(),
                    Type = property.Type,
                    Value = property.Type.Make(property.Default, context),
                };
    }

    /// <summary>The same action with the same values: the two are written the same.</summary>
    internal async System.Threading.Tasks.ValueTask<bool> Same(@this other, global::app.actor.context.@this context)
    {
        if (other.Module != Module || other.Name != Name) return false;
        var writer = new formal.Writer(context);
        await Output(writer);
        var written = new formal.Writer(context);
        await other.Output(written);
        return writer.ToString() == written.ToString();
    }

    /// <summary>Drops what the step didn't need to write — an explicit null on an optional property,
    /// a value equal to its default (the same behaviour either way) — here and in every action this one
    /// holds: its properties' actions, its branch body. What an operator is asked of keeps its null, in an <c>if</c> and an
    /// <c>assert</c> alike: <c>Right=null</c> compares with null.</summary>
    public async System.Threading.Tasks.ValueTask Reduce(global::app.actor.context.@this context)
    {
        if (Module[Name] is { } catalog)
            await Property.Reduce(catalog.Property, catalog.Property["Operator"] != null
                ? new HashSet<string> { "Left", "Right" } : new HashSet<string>(), context);
        foreach (var (_, action) in Action) await action.Reduce(context);
        for (int i = 0; i < Child.Count; i++)
            foreach (var action in Child[i].Code.Items()) await action.Reduce(context);
    }
}
