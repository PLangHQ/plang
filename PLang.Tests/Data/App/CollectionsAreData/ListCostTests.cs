namespace PLang.Tests.App.CollectionsAreData;

/// A list never changes: an add answers a new list sharing all but a log n path of the old one's rows, and a read of the
/// new list asks nothing made from the old again — no count walked, no snapshot copied.
public class ListCostTests
{
    private const int N = 10_000;

    [Test]
    public async Task TenThousandAdds_EachReadBack_CostALogNPathPerAdd_NeverAFullPass()
    {
        await using var app = global::PLang.Tests.Parent.App("/list-cost").Testing();
        var context = app.actor.list.User.Context;
        var items = Enumerable.Range(0, N).Select(i => new global::app.data.@this("", (long)i, context: context)).ToArray();

        long Bytes()
        {
            var list = new global::app.type.item.list.@this(app.type.list["list"]);
            var start = System.GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < N; i++)
            {
                list = list.Add(items[i]);
                if (list.CountRaw != i + 1 || !ReferenceEquals(list.Last(context), items[i])) return -1;
            }
            return System.GC.GetAllocatedBytesForCurrentThread() - start;
        }
        Bytes();
        var bytes = Bytes();

        // 8.41 MB measured: the rows' own log n path an add (6.65 MB of it), the new list, its rows and the change's
        // closure. An add that makes anything more for one row (a list of it, an edit's own record, a closure over the
        // edit) measured 9.29 MB; the bound sits between. A full copy of the rows an add (8 bytes a slot) is 400 MB.
        await Assert.That(bytes).IsGreaterThan(0L).Because("each new list counts and reads back what was added");
        await Assert.That(bytes).IsLessThan(8_850_000L).Because("an add makes the rows' log n path and the new list, nothing more for its one row");
    }

    [Test]
    public async Task Any_OverTenThousandRows_WhoseFirstMatches_JudgesOneRow()
    {
        await using var app = global::PLang.Tests.Parent.App("/list-cost").Testing();
        var context = app.actor.list.User.Context;
        var dict = app.type.list[typeof(global::app.type.item.dict.@this)];
        var list = new global::app.type.item.list.@this(
            Enumerable.Range(0, N).Select(i => new global::app.data.@this("", new global::app.type.item.dict.@this(dict).Set("n", (long)i), context: context)),
            app.type.list["list"]);
        var equals = new global::app.data.Operator("==");

        async Task<(long Bytes, bool Holds)> Ask(long n)
        {
            var start = System.GC.GetAllocatedBytesForCurrentThread();
            var answer = await list.Any("n", equals, new global::app.data.@this("", n, context: context), context);
            var bytes = System.GC.GetAllocatedBytesForCurrentThread() - start;
            return (bytes, answer.Success && answer.ToBoolean());
        }
        await Ask(0);
        var first = await Ask(0);
        var none = await Ask(-1);

        await Assert.That(first.Holds).IsTrue();
        await Assert.That(none.Holds).IsFalse();
        // a row judged costs the same wherever it stands: the first row's answer is a ten-thousandth of judging them all
        await Assert.That(first.Bytes * 100).IsLessThan(none.Bytes).Because("any stops at the first row that holds");
    }

    // the process's memory is measured, so nothing else runs beside it
    [Test, NotInParallel]
    public async Task TenThousandRows_ReadFromJson_HoldLessThanTenMegabytes()
    {
        await using var app = global::PLang.Tests.Parent.App("/list-cost").Testing();
        var context = app.actor.list.User.Context;
        var json = "[" + string.Join(",", Enumerable.Range(0, N).Select(i => $"{{\"id\":{i},\"name\":\"row {i}\"}}")) + "]";
        var reader = app.type.list["item"].kind["json"]!;

        long Held(out object? kept)
        {
            System.GC.Collect(); System.GC.WaitForPendingFinalizers(); System.GC.Collect();
            var before = System.GC.GetTotalMemory(true);
            kept = reader.Parse(json, context);
            return System.GC.GetTotalMemory(true) - before;
        }
        Held(out _);
        var held = Held(out var list);

        await Assert.That(((global::app.type.item.list.@this)list!).CountRaw).IsEqualTo(N);
        // 8.1 MB measured, rows and entries in immutable trees (6.8 MB in flat arrays); a tree node per element at five
        // times the flat cost would hold above 12 MB
        await Assert.That(held).IsLessThan(10_000_000L).Because("the rows' trees cost a node an element, not more");
        System.GC.KeepAlive(list);
    }
}
