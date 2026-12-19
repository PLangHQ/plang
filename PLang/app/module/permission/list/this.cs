namespace app.module.permission.list;

/// <summary>
/// The permissions given to one execution for its run alone (a <c>y</c>): each a path's Data carrying its permission, as
/// its giver signed it, held in memory and never stored. Its context holds it (<c>context.Given</c>); a child context's
/// reads through its parent's, and a parent never sees a child's. A check counts each by the same rule as a stored row.
/// </summary>
public sealed class @this
{
    private readonly global::app.actor.context.@this _context;
    private System.Collections.Immutable.ImmutableArray<global::app.data.@this> _held = [];

    /// <summary>The permissions <paramref name="context"/> holds for its run.</summary>
    internal @this(global::app.actor.context.@this context) => _context = context;

    /// <summary>Holds <paramref name="given"/> for the rest of this execution.</summary>
    internal void Add(global::app.data.@this given)
        => System.Collections.Immutable.ImmutableInterlocked.Update(ref _held, held => held.Add(given));

    /// <summary>This execution's, then each parent's, nearest first.</summary>
    internal IEnumerable<global::app.data.@this> Items
        => _context.Parent is { } parent ? _held.Concat(parent.Given.Items) : _held;
}
