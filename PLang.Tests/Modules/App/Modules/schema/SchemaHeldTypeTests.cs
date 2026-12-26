namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, rows 45ab and 45ac (decision 57): a type held in a variable whose kind is itself a type
/// goes by the closed list, and has a depth.</summary>
public class SchemaHeldTypeTests : SchemaFixture
{
    // ── 45ab ──

    public static IEnumerable<(string Word, bool InAList)> Words()
        => from word in new[] { "path", "file", "url", "goal", "variable" }
           from inAList in new[] { false, true }
           select (word, inAList);

    [Test]
    [MethodDataSource(nameof(Words))]
    public async Task S45ab_ADictOfAWordNoFieldMayBe_Stops_AndNothingSentIsMadeOne(string word, bool inAList)
    {
        var folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-outside-" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(folder);
        try
        {
            System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "away.txt"), "x");
            var sent = word switch
            {
                "url" => "http://api.test/x",
                "goal" => "Start",
                "variable" => "%secret%",
                _ => "/" + System.IO.Path.Combine(folder, "away.txt"),
            };
            await Rooted();
            App.TestIdentity();
            var asked = new System.IO.MemoryStream();
            foreach (var actor in new[] { App.actor.list.User, App.actor.list.System })
            {
                actor.Channel.Register(new global::app.channel.type.stream.@this(actor.Channel, global::app.channel.list.@this.Output,
                    asked, global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain", Framed = true });
                actor.Channel.Register(new global::app.channel.type.stream.@this(actor.Channel, global::app.channel.list.@this.Input,
                    new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes("y\ny\ny\n")), global::app.channel.ChannelDirection.Input, ownsStream: true));
            }
            // as a sender's, held and never written in a step
            var row = "{\"a\": " + System.Text.Json.JsonSerializer.Serialize(sent) + "}";
            System.IO.File.WriteAllText(At("sent.json"), inAList ? $"[{row}]" : row);
            var type = $"{{name: \"dict\", kind: {{name: \"{word}\"}}}}";
            if (inAList) type = $"{{name: \"list\", kind: {type}}}";
            await Succeeds("file.read(Path=\"sent.json\"); variable.set(Name=%request%, Value=%!data%)",
                $"variable.set(Name=%t%, Value={type})");

            var result = await Run("variable.set(Name=%form%, Value=%request%, Type=%t%)");

            await Assert.That(System.Text.Encoding.UTF8.GetString(asked.ToArray())).IsEqualTo("");
            await Assert.That(result.Success).IsFalse().Because("the step should stop");
            // a refusal, not a fault: a ServiceError is an exception of plang's own, which may name the word by chance
            await Assert.That(result.Error!.Key).IsNotEqualTo("ServiceError").Because(result.Error.Message);
            await Assert.That(result.Error.Message).Contains(word);
            await Assert.That(await IsSet("form")).IsFalse();
        }
        finally { System.IO.Directory.Delete(folder, true); }
    }

    // ── 45ac ──

    // %t% is a list of number, wrapped in a list until it is this deep
    private async Task Deep(int deep)
    {
        await Succeeds("variable.set(Name=%t%, Value={name: \"list\", kind: \"number\"})",
            "variable.set(Name=%request%, Value=[])");
        var wrap = await Goal("Wrap", "variable.set(Name=%t%, Value={name: \"list\", kind: %t%})");
        for (var i = 1; i < deep; i++)
        {
            var wrapped = await wrap.Start(Ctx);
            if (!wrapped.Success) await Assert.That(wrapped.Success).IsTrue().Because(Why(wrapped));
        }
    }

    private async Task StopsTooDeep()
    {
        var result = await Run("variable.set(Name=%form%, Value=%request%, Type=%t%)");

        await Assert.That(result.Success).IsFalse().Because("the step should stop");
        await Assert.That(result.Error!.Message).Contains("deep");
        await Assert.That(await IsSet("form")).IsFalse();
    }

    [Test] // mine: under the limit it is taken
    public async Task S45ac_SixtyDeep_IsTaken()
    {
        await Deep(60);

        await Succeeds("variable.set(Name=%form%, Value=%request%, Type=%t%)");
    }

    [Test]
    public async Task S45ac_SixtyFiveDeep_Stops()
    {
        await Deep(65);

        await StopsTooDeep();
    }

    // 10,000 deep can end the process, so it runs in one of its own: this test binary, asked for the one test below.
    // A process that dies, hangs or fails answers no 0 and takes nothing else with it.
    [Test]
    public async Task S45ac_TenThousandDeep_Stops_AndTheProcessLives()
    {
        var binary = System.IO.Path.Combine(System.AppContext.BaseDirectory, typeof(SchemaHeldTypeTests).Assembly.GetName().Name!);
        if (System.OperatingSystem.IsWindows()) binary += ".exe";
        var start = new System.Diagnostics.ProcessStartInfo(binary)
        { RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add("--treenode-filter");
        start.ArgumentList.Add($"/*/*/{nameof(SchemaHeldTypeTests)}/{nameof(Alone_TenThousandDeep)}");

        using var child = System.Diagnostics.Process.Start(start)!;
        var output = child.StandardOutput.ReadToEndAsync();
        var error = child.StandardError.ReadToEndAsync();
        try { await child.WaitForExitAsync().WaitAsync(System.TimeSpan.FromSeconds(120)); }
        catch (System.TimeoutException) { child.Kill(entireProcessTree: true); }
        await child.WaitForExitAsync();

        var said = await output + await error;
        await Assert.That(child.ExitCode).IsEqualTo(0).Because(said.Length > 1500 ? said[^1500..] : said);
    }

    [Test, Explicit] // run by the test above, never in a sweep
    public async Task Alone_TenThousandDeep()
    {
        await Deep(10_000);

        await StopsTooDeep();
    }
}
