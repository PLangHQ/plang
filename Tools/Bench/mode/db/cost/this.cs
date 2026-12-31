namespace Bench.mode.db.cost;

/// <summary>What one thing cost: its time and the bytes every thread allocated meanwhile. Written <c>12.3_us,_4.5_KB</c>,
/// which run.sh reads.</summary>
internal readonly record struct @this(double Us, double Bytes)
{
    public override string ToString() => Time(Us) + ",_" + Size(Bytes);

    internal static string Time(double us) => FormattableString.Invariant($"{(us < 1000 ? $"{us:F1}_us" : $"{us / 1000:F1}_ms")}");

    private static string Size(double bytes) => bytes < 1024 ? FormattableString.Invariant($"{bytes:F0}_B")
        : bytes < 1024 * 1024 ? FormattableString.Invariant($"{bytes / 1024:F1}_KB")
        : FormattableString.Invariant($"{bytes / 1024 / 1024:F1}_MB");

    /// <summary>The median by time of <paramref name="costs"/>.</summary>
    internal static @this Median(List<@this> costs) => costs.OrderBy(cost => cost.Us).ElementAt(costs.Count / 2);

    /// <summary>One run of <paramref name="work"/>, its cost shared over <paramref name="count"/> things.</summary>
    internal static async Task<@this> Of(Func<Task> work, int count = 1)
    {
        var meter = new meter.@this();
        await work();
        return new(meter.Elapsed.TotalMicroseconds / count, meter.All / (double)count);
    }

    /// <summary>The median of <paramref name="rounds"/> runs of <paramref name="work"/>, after at least
    /// <paramref name="warm"/> runs and <paramref name="warmMs"/> ms (.NET compiles what runs often once more, behind, a
    /// tenth of a second after it got busy); each run does <paramref name="count"/> things.</summary>
    internal static async Task<@this> Each(Func<Task> work, int count, int warm = 3, int warmMs = 300, int rounds = 9)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (var i = 0; i < warm || watch.ElapsedMilliseconds < warmMs; i++) await work();
        var costs = new List<@this>();
        for (var i = 0; i < rounds; i++) costs.Add(await Of(work, count));
        return Median(costs);
    }
}
