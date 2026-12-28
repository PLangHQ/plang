namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, rows 45w and 45x (decision 48): the word after <c>is</c>. Only a word the step wrote is
/// looked for on the disk.</summary>
public class SchemaWordTests : SchemaRuleFixture
{
    private const string AnySchema = "{ \"type\": \"object\", \"properties\": { \"n\": { \"type\": \"integer\" } } }";

    private static string[] Ask(string word) =>
    [
        $"variable.set(Name=%kind%, Value=\"{word}\")",
        "variable.set(Name=%is%, Value=false)",
        "condition.if(Left=%form%, Operator=\"is\", Right=%kind%) { variable.set(Name=%is%, Value=true) }",
    ];

    // ── 45w: a word from a variable is the value's own name, or one already known ──

    [Test]
    [Arguments("createUser", "true")]
    [Arguments("order", "false")]   // another schema, read before
    [Arguments("dict", "true")]     // mine: a type of plang's
    public async Task S45w_AKnownWordInAVariable_IsAnswered(string word, string answer)
    {
        await Succeeds("variable.set(Name=%other%, Value={id: 1}, Type=\"order.schema.json\")");
        await Made($"{{{Sent}}}");

        await Succeeds(Ask(word));

        await Assert.That(await Text("is")).IsEqualTo(answer);
    }

    [Test] // each file is there to be found, were it looked for
    [Arguments("beside", "never")]
    [Arguments("folder", "nested")]
    [Arguments("path", "never.schema.json")]
    [Arguments("path", "shelf/nested.schema.json")]
    [Arguments("above", "../")]
    [Arguments("outside", "/")]
    public async Task S45w_AWordInAVariable_NeverRead_IsUnknown_AndNothingIsAsked(string at, string word)
    {
        var folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-outside-" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(folder);
        var above = "above-" + System.Guid.NewGuid().ToString("N")[..8] + ".schema.json";
        var aboveFile = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Dir)!, above);
        try
        {
            File("never.schema.json", AnySchema);
            File("shelf/nested.schema.json", AnySchema);
            System.IO.File.WriteAllText(aboveFile, AnySchema);
            System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "away.schema.json"), AnySchema);
            if (at == "above") word += above;
            if (at == "outside") word += System.IO.Path.Combine(folder, "away.schema.json");

            await Rooted();
            App.TestIdentity();
            // whatever asks anything is heard here, and would be told yes
            var asked = new System.IO.MemoryStream();
            foreach (var actor in new[] { App.actor.list.User, App.actor.list.System })
            {
                actor.Channel.Register(new global::app.channel.type.stream.@this(actor.Channel, global::app.channel.list.@this.Output,
                    asked, global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain", Framed = true });
                actor.Channel.Register(new global::app.channel.type.stream.@this(actor.Channel, global::app.channel.list.@this.Input,
                    new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes("y\ny\ny\n")), global::app.channel.ChannelDirection.Input, ownsStream: true));
            }
            await Made($"{{{Sent}}}");

            var result = await Run(Ask(word));

            await Assert.That(System.Text.Encoding.UTF8.GetString(asked.ToArray())).IsEqualTo("");
            await Assert.That(result.Success).IsFalse().Because("the word names nothing known");
            await Assert.That(result.Error!.Key).IsEqualTo("UnknownType").Because(result.Error.Message);
        }
        finally
        {
            System.IO.Directory.Delete(folder, true);
            System.IO.File.Delete(aboveFile);
        }
    }

    // ── permission-gate 39: a file that isn't found, where a folder wasn't looked in ──

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    [Arguments(true)]
    [Arguments(false)]
    public async Task G39_AWordNotFound_NamesTheFoldersNotLookedIn(bool linked)
    {
        var folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-outside-" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(folder);
        try
        {
            System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "away.schema.json"), AnySchema);
            if (linked) System.IO.Directory.CreateSymbolicLink(System.IO.Path.Combine(Dir, "shared"), folder);
            await Rooted();

            var result = await Run("variable.set(Name=%plain%, Value={n: 1})",
                "condition.if(Left=%plain%, Operator=\"is\", Right=\"away\") { variable.set(Name=%is%, Value=true) }");

            await Assert.That(result.Error?.Key).IsEqualTo("UnknownType").Because(result.Error?.Message ?? "it went on");
            if (linked) await Assert.That(result.Error!.Message).Contains("not looked in").And.Contains("/shared");
            else await Assert.That(result.Error!.Message).IsEqualTo("Unknown type 'away'");
        }
        finally { System.IO.Directory.Delete(folder, true); }
    }

    // ── 45x: a file found in another folder is remembered ──

    // Through the folders once: the other 99 asks cost far less than searching again would. The bytes are the whole
    // process's, so it is measured in one of its own, where no other test allocates.
    [Test]
    public async Task S45x_IsAskedAHundredTimes_GoesThroughTheFoldersOnce()
        => await Alone<SchemaWordTests>(nameof(Alone_AHundredAsks));

    [Test, Explicit] // run by the test above, never in a sweep
    public async Task Alone_AHundredAsks()
    {
        for (var i = 0; i < 400; i++) File($"many/{i}/other.txt", "x");
        File("shelf/parcel.schema.json", AnySchema);
        await Succeeds("variable.set(Name=%plain%, Value={n: 1})");
        Task<global::app.goal.@this> Asking(string name, string word) => Goal(name,
            "variable.set(Name=%is%, Value=false)",
            $"condition.if(Left=%plain%, Operator=\"is\", Right=\"{word}\") {{ variable.set(Name=%is%, Value=true) }}");

        // 99 asks of the same, and the bytes they took
        async Task<long> Asks(global::app.goal.@this goal, string answer)
        {
            var from = System.GC.GetTotalAllocatedBytes(true);
            for (var i = 0; i < 99; i++)
            {
                var result = await goal.Start(Ctx);
                await Assert.That(result.Success).IsTrue().Because(Why(result));
                await Assert.That(await Text("is")).IsEqualTo(answer);
            }
            return System.GC.GetTotalAllocatedBytes(true) - from;
        }

        // a file beside the goal is looked at and never searched for: what an ask costs without going through folders
        File("box.schema.json", AnySchema);
        var box = await Asking("Beside", "box");
        await Asks(box, "false");
        var beside = await Asks(box, "false");

        var parcel = await Asking("Ask", "parcel");
        await parcel.Start(Ctx);
        await App.filesystem.root.List("parcel.schema.json", true, Ctx);
        var before = System.GC.GetTotalAllocatedBytes(true);
        await App.filesystem.root.List("parcel.schema.json", true, Ctx);
        var search = System.GC.GetTotalAllocatedBytes(true) - before;

        var asks = await Asks(parcel, "false");

        // searched each time it is 99 searches over that; remembered, it costs what the one beside the goal costs
        await Assert.That(asks).IsLessThan(beside + 30 * search)
            .Because($"99 asks took {asks:N0} bytes, 99 with the file beside the goal {beside:N0}, one search {search:N0}");
    }
}
