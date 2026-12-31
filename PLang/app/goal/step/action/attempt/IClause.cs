namespace app.goal.step.action.attempt;

/// <summary>
/// A clause an attempt of an action runs with — <c>on.cache</c>, <c>on.timeout</c>: begun before the action's work and
/// ended after it. One is made for each attempt, so what it knows between the two is its own.
/// </summary>
internal interface IClause
{
    /// <summary>Begins it for <paramref name="action"/>, on <paramref name="result"/> as it stands. A failure stops the
    /// attempt, one that is Handled answers in the action's place, and anything else lets it go on.</summary>
    Task<global::app.data.@this> Begin(global::app.goal.step.action.@this action, global::app.data.@this result,
        global::app.actor.context.@this context);

    /// <summary>Ends it, on what the attempt answered: the answer itself, or its own in that one's place. Asked only of a
    /// clause that began.</summary>
    Task<global::app.data.@this> End(global::app.data.@this result, global::app.actor.context.@this context);
}
