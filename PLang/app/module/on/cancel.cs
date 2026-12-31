namespace app.module.on;

/// <summary>
/// Cancels the running event from inside what it runs: a return out of every goal up to it. What it came before does not
/// happen (the action does not start, the value is not written), and <see cref="Value"/> is its result instead; what it
/// came after has happened, and keeps its result.
/// </summary>
[Action("cancel", Cacheable = false)]
public partial class OnCancel : IContext
{
    /// <summary>The result in place of what the event would have made. Omitted: an empty success.</summary>
    public partial data.@this? Value { get; init; }

    public async Task<data.@this> Start()
    {
        var value = Value == null ? null : await Value.Value();
        // a result that can't be read cancels nothing
        if (Value is { Success: false }) return Value;
        if (Depth() is not { } depth)
            return Context.Error(new global::app.error.@this(
                "there is nothing to cancel: no event is running here. `cancel it` stands in a goal an event calls (`before …, call X`), " +
                "and one started in parallel is inside no event", "NothingToCancel", 400));
        // Handled is what tells it from any other return as the event's frame ends it
        var cancelled = Data(value);
        (cancelled.Returned, cancelled.ReturnDepth, cancelled.Handled) = (true, depth, true);
        return cancelled;
    }

    // How many levels it goes up: each goal from here to the event, and the event's own frame. Null when none is running:
    // what is run by itself (a task, a tool, a shortcut) answers whoever started it, never an event outside it.
    private int? Depth()
    {
        var depth = 1;
        for (var frame = Context.call.Current; frame is not (null or global::app.call.isolated.@this); frame = frame.Caller)
        {
            if (frame.Event != null) return depth;
            if (frame.IsGoal) depth++;
        }
        return null;
    }
}
