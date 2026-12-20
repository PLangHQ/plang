namespace app.module;

/// <summary>
/// An action that is a clause of the action before it — <c>on.error</c>, <c>on.cache</c>, <c>on.timeout</c>. Its
/// module mints its program actions as clauses (<see cref="global::app.goal.step.action.clause.@this"/>): bound on
/// the action before them when the program is read, never started as a step. The kind answers the event it runs a
/// clause on at a moment (<see cref="Event"/>), and binds what it answers (<see cref="Bind"/>).
/// </summary>
public interface IClause
{
    /// <summary>The event <paramref name="clause"/> — the program's on.* action — runs on at <paramref name="item"/>'s
    /// moment <paramref name="name"/>, <paramref name="when"/>; null on a moment this kind of clause doesn't run on. It
    /// runs on the action whose moment came.</summary>
    global::app.@event.clause.@this? Event(global::app.goal.step.action.@this clause, global::app.type.item.@this item,
        string name, global::app.@event.When when);

    /// <summary>Binds <paramref name="clause"/> on <paramref name="on"/>, the moments it runs on (the action's own,
    /// which the action hands over when it takes its clause): each event it answers for them, added on its side.</summary>
    void Bind(global::app.goal.step.action.@this clause, global::app.@event.on.@this on);
}
