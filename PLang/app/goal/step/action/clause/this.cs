namespace app.goal.step.action.clause;

/// <summary>
/// A clause of the action before it — <c>on.error</c>, <c>on.cache</c>, <c>on.timeout</c> (its handler is an
/// <see cref="global::app.module.IClause"/>). Written after that action in its step's code, as its sibling; attached
/// to that action's own events when the program is read (<see cref="Attach"/>), and never started as a step — so it
/// neither runs nor answers <c>%!data%</c>. It fires for every actor running the program.
/// </summary>
[global::app.Attributes.PlangType("clause")]
public class @this : global::app.goal.step.action.@this
{
    /// <summary>A clause IS a distinct plang type (the role is the type): its wire shape is action's, its identity
    /// its own.</summary>
    public @this(global::app.type.list.@this types) : base(types, types[typeof(@this)]) { }

    /// <summary>A program action of this clause's kind, in <paramref name="step"/>.</summary>
    internal override global::app.goal.step.action.@this Program(global::app.goal.step.@this? step)
        => new @this(Module.App.type.list) { Module = Module, Name = Name, Step = step };

    internal override global::app.call.@this Frame(global::app.call.list.@this stack, global::app.call.setting.@this setting, Variables? variables)
        => stack.Clause(this, setting, variables);

    /// <summary>Binds this clause on <paramref name="before"/>'s own events — its handler knows which, and on
    /// which side.</summary>
    internal override void Attach(global::app.goal.step.action.@this? before, global::app.goal.step.action.list.@this code)
    {
        before?.Take((global::app.module.IClause)Module.Create(Name, Module.App.actor.list.System.Context)!, this);
    }

    /// <summary>Held by an <c>on.event</c> step, a clause runs on <paramref name="item"/>'s moment as it runs on its own
    /// action's: its kind answers the event it runs on at <paramref name="name"/>, on the side it has there, whatever
    /// <paramref name="when"/> says, held by <paramref name="binder"/> for <paramref name="actor"/>. A moment this kind of
    /// clause has no side of (<c>on.error</c> held on a start) is refused, thrown to the step, and so is an item an event
    /// runs for no action on (a step, a goal): a clause runs on an action.</summary>
    internal override global::app.@event.@this Event(global::app.type.item.@this item, string name, global::app.@event.When when,
        global::app.goal.step.action.@this binder, global::app.actor.@this actor, global::app.@event.Sub sub)
    {
        if (!actor.App.module.Modules.Any(module => module.ActionNames.Any(action => item.Has(module[action]!))))
            throw new global::app.error.AppException(new global::app.error.@this(
                $"{Module.Name}.{Name} runs on an action, and what it is held on here is none and stands for none: hold it on an action's {name}",
                "ClauseNoEvent", 400));
        var kind = (global::app.module.IClause)Module.Create(Name, actor.Context)!;
        var @event = kind.Event(this, item, name, global::app.@event.When.before) ?? kind.Event(this, item, name, global::app.@event.When.after);
        return @event?.Bound(binder, actor, sub)
            ?? throw new global::app.error.AppException(new global::app.error.@this(
                $"{Module.Name}.{Name} doesn't run on {name}: it can't be held on that moment", "ClauseNoEvent", 400));
    }

    /// <summary>A clause belongs to the step action before it, and so does what follows it.</summary>
    internal override bool Belongs(global::app.goal.step.action.@this? before) => true;

    /// <summary>A clause was attached when the program was read: its turn leaves the chain's result — and
    /// <c>%!data%</c> — as they stand.</summary>
    internal override Task<global::app.data.@this> Follow(global::app.data.@this result, actor.context.@this context)
        => Task.FromResult(result);

    /// <summary>A recovery that runs the very action it is a clause of is a retry, not a recovery.</summary>
    internal override async System.Threading.Tasks.ValueTask<global::app.error.@this?> Refuse(global::app.goal.step.action.@this? before,
        global::app.actor.context.@this context)
    {
        if (before == null) return null;
        foreach (var (_, held) in Action)
            if (await before.Same(held, context))
                return new global::app.error.@this(
                    $"the Recovery of {Module}.{Name} runs {before.Module}.{before.Name}, the action it is " +
                    "a clause of — Recovery holds what the step runs on error", "RecoveryIsTheAction", 400);
        return null;
    }

    /// <summary>A clause is shown right after the step's first action — the action it is a clause of (<c>?</c>
    /// while that action isn't known).</summary>
    internal override void Prefill(global::app.goal.step.pick.line.@this line, global::app.goal.step.pick.list.@this pick, string call) => line.Insert(call);

    /// <summary>A clause adds nothing to the known code: it binds nothing and answers no <c>%!data%</c>.</summary>
    internal override Task Know(global::app.goal.step.pick.line.@this line, global::app.goal.step.pick.list.@this pick, actor.context.@this context)
        => Task.CompletedTask;

    /// <summary>A clause's body is the action before it.</summary>
    internal override string? Nest()
        => $"`{Module.Name}.{Name}` takes no {{ }}: write the action first, then {Module.Name}.{Name} after it — " +
           $"next.action(…); {Module.Name}.{Name}(…)";
}
