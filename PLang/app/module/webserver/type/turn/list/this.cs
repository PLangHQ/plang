namespace app.module.webserver.type.turn.list;

/// <summary>The turns a web server gives, one count whatever setup a request came to. Who comes when all are taken waits, and
/// they go in the order they came. A new <see cref="Limit"/> holds at once: more go when it is higher, and when it is lower
/// nobody does until enough have ended.</summary>
internal sealed class @this
{
    private readonly object _gate = new();

    // each that waits, the longest first: set when its turn comes, or none will
    private readonly LinkedList<System.Threading.Tasks.TaskCompletionSource> _waiting = new();
    private int _taken;
    private int _limit;
    private bool _closed;

    /// <summary>How many are given at once.</summary>
    internal global::app.type.item.number.@this Limit
    {
        set
        {
            lock (_gate)
            {
                _limit = value.ToInt32();
                Next();
            }
        }
    }

    /// <summary>Takes one, or waits for it, as long as <paramref name="wait"/> and until <paramref name="stop"/>; false when
    /// it didn't come.</summary>
    internal async System.Threading.Tasks.Task<bool> Take(System.TimeSpan wait, System.Threading.CancellationToken stop)
    {
        LinkedListNode<System.Threading.Tasks.TaskCompletionSource> waiting;
        lock (_gate)
        {
            if (_closed) return false;
            if (_taken < _limit)
            {
                _taken++;
                return true;
            }
            waiting = _waiting.AddLast(new System.Threading.Tasks.TaskCompletionSource(System.Threading.Tasks.TaskCreationOptions.RunContinuationsAsynchronously));
        }
        try { await waiting.Value.Task.WaitAsync(wait, stop); }
        catch (System.Exception ex) when (ex is System.TimeoutException or System.OperationCanceledException) { }
        // it may have come as the wait ended: whoever is no longer among those that wait has it
        lock (_gate)
        {
            if (waiting.List == null) return !waiting.Value.Task.IsCanceled;
            _waiting.Remove(waiting);
            return false;
        }
    }

    /// <summary>One is given back.</summary>
    internal void Give()
    {
        lock (_gate)
        {
            _taken--;
            Next();
        }
    }

    /// <summary>No more are given: whoever waits has none coming.</summary>
    internal void Close()
    {
        lock (_gate)
        {
            _closed = true;
            foreach (var waiting in _waiting) waiting.TrySetCanceled();
            _waiting.Clear();
        }
    }

    // Those that wait go while there are turns, so nobody waits while one is free.
    private void Next()
    {
        while (_taken < _limit && _waiting.First is { } next)
        {
            _taken++;
            _waiting.RemoveFirst();
            next.Value.SetResult();
        }
    }
}
