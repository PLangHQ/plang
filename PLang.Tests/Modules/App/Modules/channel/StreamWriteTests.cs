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

    // reading %file.exists% asks for a permission, and what runs while it is asked writes to the same stream. A test
    // run's own output channel holds nothing while it writes, so only a stream channel shows it
    [Test]
    public async Task AValueWhoseReadRunsAWriteToTheSameStream_IsStillWritten()
    {
        await Rooted();
        Listen();
        var outside = System.IO.Path.GetTempFileName();
        try
        {
            var system = App.actor.list.System.Channel;
            system.Register(new global::app.channel.type.stream.@this(system, "input",
                new MemoryStream(System.Text.Encoding.UTF8.GetBytes("y\n")),
                global::app.channel.ChannelDirection.Input, ownsStream: true) { Mime = "text/plain" });
            await Ctx.Variable.Set("file", new global::app.type.item.path.file.@this(outside,
                App.type.list["path"].Kinded("file")).Relative(Ctx));
            await Goal("Note", "output.write(Data=\"noted\")");

            var went = await Run("on.event(Event=%!app.module.permission.check.on.start%, When=before, Action=goal.call(Name=\"Note\"))",
                    "output.write(Data=%file.exists%)")
                .WaitAsync(System.TimeSpan.FromSeconds(20));

            await Assert.That(went.Success).IsTrue().Because(Why(went));
            await Assert.That(Output).Contains("noted");
            await Assert.That(Output).Contains("true");
        }
        finally { System.IO.File.Delete(outside); }
    }

    // whoever writes it out sends it under a signature of then; the one a step put on the data goes along under it
    [Test]
    public async Task ASignedVariableWrittenToAPlangChannel_GoesOutUnderAFreshSignature_OverTheSteps()
    {
        App.Code.Register(new global::PLang.Tests.Shared.TestIdentity { IsBuiltIn = true });
        App.Code.SetDefault<global::app.module.identity.code.IIdentity>("test-identity");
        var written = new MemoryStream();
        var channels = Ctx.Actor.Channel;
        channels.Register(new global::app.channel.type.stream.@this(channels, "sink", written,
            global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "application/plang" });
        var signed = await Run("variable.set(Name=%order%, Value=\"an order\")",
            "signing.sign(Data=%order%); variable.set(Name=%signed%, Value=%!data%)");
        await Assert.That(signed.Success).IsTrue().Because(Why(signed));
        var held = (await Ctx.Variable.Get("signed")).Signature?.First.Nonce.ToString();
        await Assert.That(held).IsNotNull().Because("the variable holds a signature");

        var went = await (await Goal("Send", "output.write(Data=%signed%, Channel=\"sink\")")).Start(Ctx);

        await Assert.That(went.Success).IsTrue().Because(Why(went));
        var sent = System.Text.Encoding.UTF8.GetString(written.ToArray());
        var wire = System.Text.Json.Nodes.JsonNode.Parse(sent)!;
        await Assert.That(wire["nonce"]!.GetValue<string>()).IsNotEqualTo(held!);
        await Assert.That(wire["value"]!["nonce"]?.GetValue<string>()).IsEqualTo(held);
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
