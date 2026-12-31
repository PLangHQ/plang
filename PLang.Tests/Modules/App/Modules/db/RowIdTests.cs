using id = global::app.module.db.code.sqlite.id.@this;

namespace PLang.Tests.App.Modules.db;

/// <summary>The ids new rows get: the milliseconds, then a number of 22 bits that starts by chance in each. Each counter's grow,
/// and two counters, as two programs have, don't give the same.</summary>
public class RowIdTests
{
    private const int Counter = 1 << 22;

    // more than a millisecond has room for, however fast the machine is
    [Test] public async Task OnesOfOneCounter_Grow_AlsoPastWhatAMillisecondHolds()
    {
        var counter = new id();
        // the clock stands still for it: its last one is of a millisecond that hasn't come
        var ahead = (counter.Next() >> 22) + 1_000_000;
        typeof(id).GetField("_last", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(counter, (ahead << 22) + Counter - 2);

        var all = Enumerable.Range(0, 3).Select(_ => counter.Next()).ToList();

        await Assert.That(all.Select(each => each - (ahead << 22))).IsEquivalentTo(new long[] { Counter - 1, Counter, Counter + 1 });
    }

    [Test] public async Task OnesOfOneCounter_AreEachTheirOwn_FromManyThreadsAtOnce()
    {
        var counter = new id();
        var all = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => Enumerable.Range(0, 20_000).Select(_ => counter.Next()).ToList())));

        await Assert.That(all.SelectMany(each => each).Distinct().Count()).IsEqualTo(8 * 20_000);
        // whoever asks later has a higher one, on each thread
        foreach (var each in all) await Assert.That(each.Zip(each.Skip(1)).All(two => two.First < two.Second)).IsTrue();
    }

    [Test] public async Task TwoOfOneCounter_InOneMillisecond_DifferByOne()
    {
        var counter = new id();
        var all = Enumerable.Range(0, 20_000).Select(_ => counter.Next()).ToList();
        var same = all.Zip(all.Skip(1)).Where(two => two.First >> 22 == two.Second >> 22).ToList();

        await Assert.That(same.Count).IsGreaterThan(1000);
        await Assert.That(same.All(two => two.Second - two.First == 1)).IsTrue();
    }

    // each is asked for its first, so nearly all of them in one of a few milliseconds
    [Test] public async Task ManyCounters_DontStartAtTheSamePlace()
    {
        var all = Enumerable.Range(0, 200).Select(_ => new id()).ToList().Select(counter => counter.Next() & (Counter - 1)).ToList();

        await Assert.That(all.Distinct().Count()).IsGreaterThan(195);
        // from all of the half they may start in: none that high in 200 is once in 10^12
        await Assert.That(all.Max()).IsGreaterThan(Counter / 2 / 8 * 7);
        // the other half is left to count in
        await Assert.That(all.Max()).IsLessThan(Counter / 2);
    }
}
