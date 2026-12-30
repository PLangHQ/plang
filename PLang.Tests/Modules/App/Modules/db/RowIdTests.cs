using id = global::app.module.db.code.sqlite.id.@this;

namespace PLang.Tests.App.Modules.db;

/// <summary>The ids new rows get: each counter's grow, and two counters, as two programs have, don't give the same.</summary>
public class RowIdTests
{
    private const int Counter = 1 << 12;

    // more than a millisecond has room for, however fast the machine is
    [Test] public async Task OnesOfOneCounter_Grow_AlsoPastWhatAMillisecondHolds()
    {
        var counter = new id();
        var all = Enumerable.Range(0, Counter * 50).Select(_ => counter.Next()).ToList();

        await Assert.That(all.Zip(all.Skip(1)).All(each => each.First < each.Second)).IsTrue();
        await Assert.That(all[0] > 0).IsTrue();
    }

    [Test] public async Task OnesOfOneCounter_AreEachTheirOwn_FromManyThreadsAtOnce()
    {
        var counter = new id();
        var all = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => Enumerable.Range(0, Counter * 5).Select(_ => counter.Next()).ToList())));

        await Assert.That(all.SelectMany(each => each).Distinct().Count()).IsEqualTo(8 * Counter * 5);
        // whoever asks later has a higher one, on each thread
        foreach (var each in all) await Assert.That(each.Zip(each.Skip(1)).All(two => two.First < two.Second)).IsTrue();
    }

    // each is asked for its first, so nearly all of them in one of a few milliseconds
    [Test] public async Task ManyCounters_DontStartAtTheSamePlace()
    {
        var all = Enumerable.Range(0, 200).Select(_ => new id()).ToList().Select(counter => counter.Next()).ToList();

        await Assert.That(all.Select(each => each & (Counter - 1)).Distinct().Count()).IsGreaterThan(100);
        await Assert.That(all.Select(each => each >> 12 & 1023).Distinct().Count()).IsGreaterThan(100);
        // half of what a millisecond holds is left to count in
        await Assert.That(all.Max(each => each & (Counter - 1))).IsLessThan(Counter / 2);
    }
}
