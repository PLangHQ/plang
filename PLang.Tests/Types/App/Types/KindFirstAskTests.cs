namespace PLang.Tests.App.Types;

/// <summary>
/// A type's kind is made by the first who asks for it: a value made where no app is in reach costs nothing for one, and
/// answers the same when it is asked.
/// </summary>
public class KindFirstAskTests
{
    [Test]
    public async Task ATextMadeFromAString_MakesNoKind()
    {
        for (var i = 0; i < 200; i++) Make();
        var before = System.GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++) Make();
        var each = (System.GC.GetAllocatedBytesForCurrentThread() - before) / 1000;

        // 280 with none made, 5,584 with its class's format read and its kind made
        await Assert.That(each).IsLessThan(2_900);

        static void Make() { global::app.type.item.text.@this text = "a"; System.GC.KeepAlive(text); }
    }

    [Test]
    public async Task ItsKind_IsWhatItsClassDeclares()
    {
        global::app.type.item.text.@this text = "a";

        await Assert.That(text.Type.kind.IsEmpty).IsTrue();
        await Assert.That(text.Type.kind.Mime).Contains("text/plain");
        await Assert.That(new global::app.type.@this("text", typeof(global::app.type.item.text.@this), "nosuch").kind.Name).IsEqualTo("nosuch");
        await Assert.That(new global::app.type.@this("nosuch").kind.IsEmpty).IsTrue();
    }

    [Test]
    public async Task ManyFirstAsksAtOnce_GetOneKind()
    {
        for (var round = 0; round < 200; round++)
        {
            var type = new global::app.type.@this("text", typeof(global::app.type.item.text.@this));
            using var start = new System.Threading.Barrier(8);
            var kinds = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Factory.StartNew(() =>
            {
                start.SignalAndWait();
                return type.kind;
            }, System.Threading.CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)));

            await Assert.That(kinds.All(kind => ReferenceEquals(kind, type.kind))).IsTrue();
        }
    }
}
