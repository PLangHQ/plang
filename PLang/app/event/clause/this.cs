namespace app.@event.clause;

/// <summary>
/// An event that runs a clause — the program's <c>on.error</c>, <c>on.cache</c>, <c>on.timeout</c> — on the action whose
/// moment came: the action of the frame it runs in, which that action pushed for its whole run. Bound when the program is
/// read on the action it follows, for every actor; or held by an <c>on.event</c> step, on the moment it names, for the
/// actor that bound it. At each run the clause's handler is minted with that run's context (its parameters read there —
/// a cache key renders per run).
/// </summary>
public sealed class @this : global::app.@event.@this
{
    private readonly global::app.goal.step.action.@this _clause;
    private readonly Func<global::app.module.ICodeGenerated, global::app.goal.step.action.@this, global::app.data.@this,
        global::app.actor.context.@this, Task<global::app.data.@this>> _fire;
    private readonly global::app.@event.Sub _sub;

    /// <summary>The clause <paramref name="clause"/>, run <paramref name="when"/> the moment <paramref name="name"/> of
    /// <paramref name="on"/>'s item, by the app's System.</summary>
    internal @this(string name, global::app.@event.When when, global::app.goal.step.action.@this clause,
        global::app.@event.on.@this on,
        Func<global::app.module.ICodeGenerated, global::app.goal.step.action.@this, global::app.data.@this,
            global::app.actor.context.@this, Task<global::app.data.@this>> fire)
        : this(on.item!, name, when, clause, clause.Module.App.actor.list.System, null, global::app.@event.Sub.inherit, fire)
    { }

    private @this(global::app.type.item.@this item, string name, global::app.@event.When when,
        global::app.goal.step.action.@this clause, global::app.actor.@this actor, global::app.goal.step.action.@this? binder,
        global::app.@event.Sub sub,
        Func<global::app.module.ICodeGenerated, global::app.goal.step.action.@this, global::app.data.@this,
            global::app.actor.context.@this, Task<global::app.data.@this>> fire)
        : base(item, name, when, actor)
    {
        _clause = clause;
        action = binder;
        _sub = sub;
        _fire = fire;
    }

    /// <summary>This clause's event as <paramref name="binder"/> (an <c>on.event</c> step's) holds it: for
    /// <paramref name="actor"/>, a sub app taking it in as <paramref name="sub"/> says.</summary>
    internal @this Bound(global::app.goal.step.action.@this binder, global::app.actor.@this actor, global::app.@event.Sub sub)
        => new(Item, Name, When.Value, _clause, actor, binder, sub, _fire);

    /// <summary>The <c>on.event</c> action that holds it; none for a clause the program binds on its action.</summary>
    internal override global::app.goal.step.action.@this? action { get; }

    internal override bool IsInheritable => _sub == global::app.@event.Sub.inherit;

    internal override async Task<global::app.data.@this> Start(global::app.type.item.@this item,
        global::app.data.@this result, global::app.actor.context.@this context)
    {
        // the action whose moment came is the one running: its frame is the current one for its whole run
        if (context.call.Current?.Action is not { } running) return result;
        var (handler, error) = await _clause.Bind(context);
        if (error != null) return context.Error(error);
        return await _fire(handler!, running, result, context);
    }
}
