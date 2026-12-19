namespace app.module;

/// <summary>
/// An action that is a clause of the action before it — <c>on.error</c>, <c>on.cache</c>, <c>on.timeout</c>. Its
/// module mints its program actions as clauses (<see cref="global::app.goal.step.action.clause.@this"/>): bound on
/// the action before them when the program is read, never started as a step.
/// </summary>
public interface IClause
{
    /// <summary>Binds <paramref name="clause"/> — the program's on.* action — on <paramref name="on"/>, the moments it
    /// runs on (the action's own, which the action hands over when it takes its clause): added to the ones this kind of
    /// clause answers, on the side it answers them. It runs on the action whose moment came.</summary>
    void Bind(global::app.goal.step.action.@this clause, global::app.@event.on.@this on);
}
