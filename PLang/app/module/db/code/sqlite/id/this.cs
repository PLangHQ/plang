namespace app.module.db.code.sqlite.id;

/// <summary>
/// The ids of new rows: whole numbers of 64 bits that grow with time, the milliseconds since 2015 first, then a number of 22
/// bits that starts by chance in each new millisecond and grows by one. No two that are asked for here are the same, however
/// many ask at once. Two programs, each with ids of its own, give the same one about once in two million times that both make a
/// row in one millisecond.
/// </summary>
internal sealed class @this
{
    private const int CounterBits = 22;

    // where the number starts in a millisecond is under this, so half of it is always left to count in
    private const int Start = 1 << (CounterBits - 1);

    private readonly DateTimeOffset _began = new(2015, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private long _last;

    /// <summary>One nobody has. More in a millisecond than the number holds go on in the next one, and so do they when the
    /// clock is set back.</summary>
    internal long Next()
    {
        while (true)
        {
            var last = Volatile.Read(ref _last);
            var now = (DateTimeOffset.UtcNow - _began).Ticks / TimeSpan.TicksPerMillisecond;
            // by chance only where a millisecond begins: two programs that took a new number each time would both climb to the
            // top of it, and meet there
            var next = now > last >> CounterBits ? now << CounterBits | (long)Random.Shared.Next(Start) : last + 1;
            if (Interlocked.CompareExchange(ref _last, next, last) == last) return next;
        }
    }
}
