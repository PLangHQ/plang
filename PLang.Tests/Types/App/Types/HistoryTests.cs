namespace PLang.Tests.App.Types;

/// <summary>A value's history, one object for every holder of the value: the value a file parses to is added to by one use
/// while another reads it.</summary>
public class HistoryTests
{
    private static global::app.type.item.@this Text(string value) => (global::app.type.item.text.@this)value;

    [Test]
    public async Task WhatIsAddedAtOnce_IsAllThere_AndAReaderSeesNoGap()
    {
        const int Writers = 8, Each = 50;
        for (var round = 0; round < 50; round++)
        {
            var value = Text("Ada");
            var gaps = 0;
            using var ready = new System.Threading.Barrier(Writers + 1);
            var writers = Enumerable.Range(0, Writers).Select(w => Task.Factory.StartNew(() =>
            {
                ready.SignalAndWait();
                for (var i = 0; i < Each; i++) value.history.Add(Text($"prior {w} {i}"));
            }, TaskCreationOptions.LongRunning)).ToArray();
            var reader = Task.Factory.StartNew(() =>
            {
                ready.SignalAndWait();
                while (!Task.WhenAll(writers).IsCompleted)
                {
                    var list = value.history.list;
                    for (var i = 0; i < list.Count; i++) if (list[i] is null) gaps++;
                }
            }, TaskCreationOptions.LongRunning);
            await Task.WhenAll([.. writers, reader]);

            await Assert.That(value.history.list.Count).IsEqualTo(Writers * Each);
            await Assert.That(gaps).IsEqualTo(0);
        }
    }
}
