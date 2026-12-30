namespace app.module.db.code.sqlite.id;

/// <summary>
/// The ids of new rows: whole numbers of 64 bits that grow with time, the milliseconds since 2015 first, then ten bits that
/// say which process, then a counter of twelve. Every row made in this process gets its id from the one there is, so no two
/// get the same however many ask at once.
/// </summary>
internal sealed class @this
{
    private const int CounterBits = 12, ProcessBits = 10;

    private readonly DateTimeOffset _began = new(2015, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private readonly long _process;
    // the milliseconds and the counter of the last one, as one number
    private long _last;

    internal @this()
    {
        // two processes on one machine have numbers close to each other, and two machines have names
        long machine = 0;
        foreach (var letter in Environment.MachineName) machine = unchecked(machine * 31 + letter);
        _process = (machine + Environment.ProcessId) & ((1 << ProcessBits) - 1);
    }

    /// <summary>One nobody has. More in a millisecond than the counter holds go on in the next one, and so do they when the
    /// clock is set back.</summary>
    internal long Next()
    {
        while (true)
        {
            var last = Volatile.Read(ref _last);
            var now = (DateTimeOffset.UtcNow - _began).Ticks / TimeSpan.TicksPerMillisecond << CounterBits;
            var next = Math.Max(now, last + 1);
            if (Interlocked.CompareExchange(ref _last, next, last) != last) continue;
            var counter = next & ((1 << CounterBits) - 1);
            return next >> CounterBits << (CounterBits + ProcessBits) | _process << CounterBits | counter;
        }
    }
}
