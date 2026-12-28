using PLang.Tests.App.Modules.schema;

namespace PLang.Tests.App.Modules.channel;

/// <summary>What a stream channel's write keeps to, however a value is read before the stream is held: a message leaves
/// whole, a failed write leaves the channel usable, and a file's content is held no more than once.</summary>
public class StreamWriteTests : variable.NeverSetFixture
{
    [Test]
    public async Task ManyTasksWritingAtOnce_EachLineIsWhole()
    {
        Listen();
        var channel = Ctx.Actor.Channel.Get(global::app.channel.list.@this.Output)!;
        var lines = Enumerable.Range(0, 300).Select(i => $"line-{i}-" + new string((char)('a' + i % 26), 2000)).ToList();

        var results = await Task.WhenAll(lines.Select(line => Task.Run(() => channel.Write(Ctx.Ok(line)))));

        foreach (var result in results)
            await Assert.That(result.Success).IsTrue().Because(Why(result));
        var written = Output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Order().ToList();
        await Assert.That(written.SequenceEqual(lines.Order())).IsTrue().Because($"{written.Count} lines came out");
    }

    [Test]
    public async Task AValueThatFailsAsItIsWritten_AnswersItsError_AndTheNextWriteGoesThrough()
    {
        Listen();

        var failed = await (await Goal("Fails", "output.write(Data=[\"%nme%\"])")).Start(Ctx);
        var next = (await Goal("Next", "output.write(Data=\"next\")")).Start(Ctx);

        await Stops(failed, "%nme%");
        var went = await next.WaitAsync(System.TimeSpan.FromSeconds(10));
        await Assert.That(went.Success).IsTrue().Because(Why(went));
        await Assert.That(Output).Contains("next");
    }

    [Test]
    public async Task ALargeFileWrittenToAChannel_IsHeldOnceAtMost()
        => await SchemaFixture.Alone<StreamWriteTests>(nameof(Measured));

    // alone in a process: what it counts is every thread's
    [Test, Explicit]
    public async Task Measured()
    {
        const int size = 32 * 1024 * 1024;
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Dir, "big.bin"), new byte[size]);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Dir, "small.bin"), new byte[16]);
        var channels = Ctx.Actor.Channel;
        channels.Register(new global::app.channel.type.stream.@this(channels, "sink", System.IO.Stream.Null,
            global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "application/octet-stream" });
        const string write = "output.write(Data=%!data%, Channel=\"sink\")";
        // the first write pays for what is made once
        var warm = await Run("file.read(Path=\"small.bin\")", write);
        await Assert.That(warm.Success).IsTrue().Because(Why(warm));
        var goal = await Goal("Big", "file.read(Path=\"big.bin\")", write);

        var before = System.GC.GetTotalAllocatedBytes(precise: true);
        var result = await goal.Start(Ctx);
        var allocated = System.GC.GetTotalAllocatedBytes(precise: true) - before;

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        // held once it is the file's size and buffers; held twice, twice the size
        await Assert.That(allocated).IsLessThan(size * 3L / 2);
    }
}
