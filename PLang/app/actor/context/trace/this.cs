namespace app.actor.context.trace;

/// <summary>
/// Per-context trace identity. Made at its Context's first ask for it, shared across every goal,
/// step, and LLM call that runs inside that Context. Used to correlate runtime
/// activity with diagnostic output written under <c>.build/traces/{Id}/...</c>.
///
/// Sub-goals do not get their own Trace — they share the parent Context's Trace.
/// Each new Context (e.g. a forked actor) gets its own.
///
/// Accessible from PLang as <c>%!trace.id%</c>; a plang value, written as its id and start.
/// </summary>
public sealed class @this : global::app.type.item.@this
{
    /// <summary>
    /// Sortable + unique identifier: <c>{ticks}_{guid8}</c>.
    /// Ticks make file listings sort by build order; the guid suffix prevents
    /// collisions when two contexts are constructed in the same tick.
    /// </summary>
    [global::app.Out, global::app.Debug, global::app.LlmBuilder]
    public global::app.type.item.text.@this Id { get; }

    /// <summary>
    /// When its Context was made, whenever the trace was first asked for.
    /// </summary>
    [global::app.Out, global::app.Debug]
    public global::app.type.item.datetime.@this Started { get; }

    /// <summary>The trace of a context made at <paramref name="started"/> (UTC), of the app's <paramref name="types"/>: its
    /// own, and its time's datetime.</summary>
    public @this(DateTimeOffset started, global::app.type.list.@this types) : base(types[typeof(@this)])
    {
        Started = new(started, types[typeof(global::app.type.item.datetime.@this)]);
        Id = $"{started.Ticks}_{Guid.NewGuid().ToString("N")[..8]}";
    }
}
