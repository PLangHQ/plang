namespace app.call.clause;

/// <summary>
/// The frame of a clause (<c>on.error</c>, <c>on.cache</c>, <c>on.timeout</c>): it runs under the frame of the action it
/// wraps, its <see cref="call.@this.Caller"/>, and stands where that one stands — its goal and step are its caller's.
/// Nothing of it is left once it has run: its caller goes on.
/// </summary>
public sealed class @this : call.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>plang's own: no step names a frame's kind.</summary>
    public static bool Internal => true;

    /// <summary>A clause's frame; <paramref name="variables"/> the store a diff captures (none: it captures none).</summary>
    internal @this(global::app.type.@this type, list.@this stack, global::app.goal.step.action.@this action,
        Variables? variables)
        : base(null, type, stack.Current, stack.Current, stack, variables) => Action = action;

    /// <summary>A clause's frame come back from a snapshot, under <paramref name="stack"/>'s current frame: with no action,
    /// as it was kept.</summary>
    private @this(global::app.type.item.dict.@this record, global::app.type.@this type, list.@this stack, global::app.actor.context.@this context)
        : base(record, type, stack, context) { }

    /// <summary>The clause it runs: in a trace, never kept, since its rest is nothing either way.</summary>
    [Out, Debug]
    public override global::app.goal.step.action.@this? Action { get; }

    /// <summary>Its caller's goal — it stands where the action it wraps stands.</summary>
    public override global::app.goal.@this? Goal => Caller?.Goal;

    /// <summary>Its caller's step.</summary>
    public override global::app.goal.step.@this? Step => Caller?.Step;

    /// <summary>A clause's frame passes through; a stored one's record comes back as one, made under the current frame of
    /// the stack <paramref name="data"/>'s context calls, not entered.</summary>
    public static new @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data) => raw switch
    {
        @this frame => frame,
        global::app.type.item.dict.@this record => new @this(record, type ?? data.Context.App.type.list[typeof(@this)], data.Context.call, data.Context),
        _ => null,
    };
}
