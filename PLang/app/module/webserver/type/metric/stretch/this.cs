namespace app.module.webserver.type.metric.stretch;

/// <summary>What was counted in one stretch of time, a minute or an hour. How long a request took is a count in one of 72
/// slots, each a quarter wider than the one before, so what is asked of them is right within a slot.</summary>
internal sealed class @this(long at)
{
    private const int Slots = 72;
    private const double First = 0.05, Wider = 1.25;

    // the slots from the first that has any to the last: most routes are asked little, and always take about as long
    private int[] _slot = [];
    private int _from;

    /// <summary>Which it is, counted from the clock's beginning.</summary>
    internal long At => at;

    /// <summary>How many requests.</summary>
    internal long Count { get; private set; }

    /// <summary>How many of them went wrong.</summary>
    internal long Error { get; private set; }

    /// <summary>The longest one, in milliseconds.</summary>
    internal double Max { get; private set; }

    /// <summary>One more, that took <paramref name="time"/> milliseconds.</summary>
    internal void Add(double time, bool isError)
    {
        Count++;
        if (isError) Error++;
        Max = System.Math.Max(Max, time);
        // a slot goes up to its own width, that one with it
        var slot = time <= First ? 0 : (int)System.Math.Ceiling(System.Math.Log(time / First, Wider));
        Add(System.Math.Min(slot, Slots - 1), 1);
    }

    /// <summary>All that <paramref name="other"/> counted too.</summary>
    internal void Add(@this other)
    {
        Count += other.Count;
        Error += other.Error;
        Max = System.Math.Max(Max, other.Max);
        for (var i = 0; i < other._slot.Length; i++) Add(other._from + i, other._slot[i]);
    }

    private void Add(int slot, int count)
    {
        if (_slot.Length == 0) (_slot, _from) = (new int[1], slot);
        else if (slot < _from || slot >= _from + _slot.Length)
        {
            var from = System.Math.Min(slot, _from);
            var wider = new int[System.Math.Max(slot + 1, _from + _slot.Length) - from];
            _slot.CopyTo(wider, _from - from);
            (_slot, _from) = (wider, from);
        }
        _slot[slot - _from] += count;
    }

    /// <summary>The time, in milliseconds, that <paramref name="share"/> of them took no longer than: the middle of its slot,
    /// which may be over the longest there was. Null when there are none.</summary>
    internal double? Within(double share)
    {
        var left = (long)System.Math.Ceiling(share * Count);
        for (var i = 0; i < _slot.Length; i++)
            if ((left -= _slot[i]) <= 0) return Middle(_from + i);
        return null;
    }

    private static double Middle(int slot)
    {
        var width = First * System.Math.Pow(Wider, slot);
        return slot == 0 ? width / 2 : (width + width / Wider) / 2;
    }
}
