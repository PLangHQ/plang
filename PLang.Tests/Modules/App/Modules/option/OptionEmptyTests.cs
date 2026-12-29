using PLang.Tests.App.Modules.llm;
using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.option;

/// <summary>An option whose variable holds nothing reads as when the step names none: what the settings hold for it, its
/// default, or nothing. Neither the variable nor the default is worked out before the action reads the option.</summary>
public class OptionEmptyTests : NeverSetFixture
{
    private const string Empty = "variable.set(Name=%n%, Value=null)";
    // a field the schema has and that wasn't sent
    private const string Unsent = "variable.set(Name=%form%, Value={\"name\": \"a\"}, Type=\"form.schema.json\")";

    private void Schema() => System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, "form.schema.json"),
        """{ "type": "object", "properties": { "name": { "type": "string" }, "by": { "type": "string" }, "temp": { "type": "number" } } }""");

    private const string Kept = "variable.set(Name=%pieces%, Value=%!data%)";

    private async Task<string> Pieces()
        => string.Join("|", ((global::app.type.item.list.@this)await Ctx.Variable.Value("pieces")).Items(Ctx).Select(piece => piece.Peek().ToString()));

    // ── a default ──

    [Test]
    [Arguments("%n%", null, "a|b;c")]
    [Arguments("%n%", ";", "a,b|c")]
    [Arguments("%form.by%", null, "a|b;c")]
    [Arguments("%form.by%", ";", "a,b|c")]
    public async Task AnEmptyVariable_IsAsNoneNamed(string by, string? setting, string pieces)
    {
        Schema();
        string[] before = setting == null ? [Empty, Unsent]
            : [Empty, Unsent, $"variable.set(Name=%!list.split.setting.separator%, Value=\"{setting}\")"];

        var none = await Run([.. before, $"list.split(Value=\"a,b;c\"); {Kept}"]);
        await Assert.That(none.Success).IsTrue().Because(Why(none));
        await Assert.That(await Pieces()).IsEqualTo(pieces).Because("the step that names none");

        var result = await Run([.. before, $"list.split(Value=\"a,b;c\", Separator={by}); {Kept}"]);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Pieces()).IsEqualTo(pieces);
    }

    // a setting that can't be read stops the step as when the step names none
    [Test]
    public async Task ASettingThatCantBeRead_BehindAnEmptyVariable_StopsTheStep()
    {
        const string setting = "variable.set(Name=%!http.setting.timeout%, Value=\"soon\")";

        var none = await Run(setting, "http.request(Url=\"http://127.0.0.1:1/a\")");
        var result = await Run(Empty, setting, "http.request(Url=\"http://127.0.0.1:1/a\", Timeout=%n%)");

        await Assert.That(none.Success).IsFalse();
        await Assert.That(result.Error?.Key).IsEqualTo(none.Error!.Key).Because(Why(result) + " / none named: " + Why(none));
    }

    // what C# put an action together with is a plain Data, which stops nothing: it says why, and is never the default
    [Test]
    public async Task ASettingThatCantBeRead_BehindAPlainEmptyData_IsNeverTheDefault()
    {
        await Run(Empty);
        Ctx.Setting.Set($"{App.Module("error")!["throw"]!.Address}.status", "banana");
        var status = new global::app.data.@this("status",
            new global::app.type.item.variable.parser.@this("%n%", App.type.list).Variable.Single(), context: Ctx)
            .As<global::app.type.item.status.@this>();
        await using var call = Ctx.call.Push(await Ctx.Action("error.throw(Message=\"m\")"), await Ctx.call.Setting());

        var value = await status.Value();

        await Assert.That(status.Success).IsFalse();
        await Assert.That(value).IsNull();
    }

    // a setting whose own variable is empty too: its default is next
    [Test]
    public async Task ASettingThatIsEmptyItself_IsTheDefault()
    {
        await Run(Empty);
        var action = await Ctx.Action("list.split(Value=\"a,b;c\", Separator=%n%)");
        var none = await Ctx.Action("list.split(Value=\"a,b;c\")");
        Ctx.Setting.Set($"{action.Address}.separator", new global::app.data.@this("separator",
            new global::app.type.item.variable.parser.@this("%n%", App.type.list).Variable.Single(), context: Ctx));

        foreach (var split in new[] { action, none })
        {
            var result = await split.Start(Ctx);

            await Assert.That(result.Success).IsTrue().Because(Why(result));
            await Assert.That(((global::app.type.item.list.@this)(await result.Value())!).CountRaw).IsEqualTo(2);
        }
    }

    // ── a clause's ──

    // the clause asks its own action's setting, never that of the action it follows
    [Test]
    [Arguments("error", "throw", false)]
    [Arguments("on", "error", true)]
    public async Task AClausesEmptyOption_IsItsOwnActionsSetting(string module, string action, bool ignored)
    {
        Ctx.Setting.Set($"{App.Module(module)![action]!.Address}.ignore", true);

        var result = await Run(Empty, "error.throw(Message=\"boom\", Key=\"Boom\"); on.error(Ignore=%n%)");

        await Assert.That(result.Success).IsEqualTo(ignored).Because(Why(result));
    }

    // ── none ──

    [Test]
    [Arguments("%n%")]
    [Arguments("%form.temp%")]
    public async Task AnEmptyTemperature_IsNotSent(string temperature)
    {
        Schema();
        var sent = new List<string>();
        LlmTestHelper.SetupMockHttp(App).Handler = async request =>
        {
            sent.Add(await request.Content!.ReadAsStringAsync());
            return LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse("hello"));
        };

        var result = await Run(Empty, Unsent, $"llm.query(Message=[{{Role: \"user\", Content: \"hi\"}}], Temperature={temperature})");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(sent.Count).IsEqualTo(1);
        await Assert.That(sent[0]).DoesNotContain("temperature");
    }

    // ── required ──

    [Test]
    public async Task AnEmptyRequiredOption_StopsTheStep_NeverAsACSharpFault()
    {
        var result = await Run(Empty, "list.range(From=1, To=%n%)");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Status.Code).IsEqualTo(400).Because(Why(result));
        await Assert.That(Why(result)).DoesNotContain("NullReference");
    }

    // one the class doesn't mark [IsNotNull] stops as when the step leaves it out
    [Test]
    [Arguments("setting.save(Setting=%n%)", "setting")]
    [Arguments("setting.remove(Setting=%n%)", "setting")]
    [Arguments("list.split(Value=%n%)", "value")]
    public async Task AnEmptyRequiredOption_StopsAsOneLeftOut(string step, string option)
    {
        var result = await Run(Empty, step);

        await Assert.That(result.Error?.Key).IsEqualTo("MissingRequiredProperty").Because(Why(result));
        await Assert.That(result.Error!.Message).IsEqualTo($"Required property '{option}' is missing or null");
    }

    // ── a record with a default of its own ──

    [Test]
    [Arguments("Conversation")]
    [Arguments("Limit")]
    public async Task AnEmptyRecord_IsItsDefault(string option)
    {
        var sent = 0;
        LlmTestHelper.SetupMockHttp(App).Handler = _ =>
        {
            sent++;
            return Task.FromResult(LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse("hello")));
        };

        var result = await Run(Empty, $"llm.query(Message=[{{Role: \"user\", Content: \"hi\"}}], {option}=%n%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(sent).IsEqualTo(1);
    }

    // ── an archive's ──

    [Test]
    public async Task AnArchivesEmptyLevelAndMax_AreTheSettings()
    {
        var result = await Run(Empty, "archive.pack(Value=\"hello\", Level=%n%); variable.set(Name=%packed%, Value=%!data%)",
            "archive.unpack(Value=%packed%, Max=%n%); variable.set(Name=%text%, Value=%!data%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("text")).IsEqualTo("hello");

        var small = await Run("variable.set(Name=%!archive.setting.max%, Value=\"1 b\")", "archive.unpack(Value=%packed%, Max=%n%)");

        await Assert.That(small.Error?.Key).IsEqualTo("ArchiveTooLarge").Because(Why(small));
    }

    // ── read another way than the rest ──

    [Test]
    public async Task ATimersEmptyName_IsTheSetting_AtItsStartAndItsEnd()
    {
        Ctx.Setting.Set($"{App.Module("timer")!["start"]!.Address}.name", "work");
        Ctx.Setting.Set($"{App.Module("timer")!["end"]!.Address}.name", "work");

        var started = await Run(Empty, "timer.start(Name=%n%)", "timer.start(Name=\"other\")", "timer.end(Name=%n%)");
        await Assert.That(started.Success).IsTrue().Because(Why(started));

        var again = await Run("timer.end(Name=\"work\")");
        await Assert.That(again.Success).IsFalse().Because("the one that was ended is the setting's");
    }

    [Test]
    public async Task AThrowsEmptyMessage_IsTheSetting()
    {
        Ctx.Setting.Set($"{App.Module("error")!["throw"]!.Address}.message", "it broke");

        var result = await Run(Empty, "error.throw(Message=%n%)");

        await Assert.That(result.Error!.Message).IsEqualTo("it broke");
    }

    [Test]
    public async Task ARequestsEmptyHeader_IsTheSetting_AndAnEmptyDictIsNot()
    {
        Schema();
        var sent = new List<bool>();
        LlmTestHelper.SetupMockHttp(App).Handler = request =>
        {
            sent.Add(request.Headers.Contains("X-From"));
            return Task.FromResult(LlmTestHelper.JsonResponse("{}"));
        };
        Ctx.Setting.Set($"{App.Module("http")!["request"]!.Address}.header", new Dictionary<string, object?> { ["X-From"] = "a" });

        var result = await Run(Empty, Unsent, "http.request(Url=\"http://127.0.0.1:1/a\", Header=%n%)",
            "http.request(Url=\"http://127.0.0.1:1/a\", Header=%form.by%)",
            "http.request(Url=\"http://127.0.0.1:1/a\", Header={})");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(string.Join(",", sent)).IsEqualTo("True,True,False");
    }

    // a clean start takes nothing but what its step writes, so an empty one is no way to its setting there
    [Test]
    [Arguments("", true)]
    [Arguments(", Clean=true", false)]
    public async Task AProgramsEmptyEnvironment_IsTheSetting_ButNotForACleanStart(string clean, bool isThere)
    {
        await App.GivePrograms();
        Ctx.Setting.Set($"{App.Module("terminal")!["start"]!.Address}.environment", new Dictionary<string, object?> { ["FROM"] = "setting" });

        var result = await Run(Empty, $"terminal.start(App=\"//usr/bin/env\", Environment=%n%{clean}); variable.set(Name=%said%, Value=%!data%)",
            "file.save(Path=\"said.txt\", Value=%said%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(System.IO.File.ReadAllText(System.IO.Path.Combine(Dir, "said.txt")).Contains("FROM=setting")).IsEqualTo(isThere);
    }

    // ── a channel's and a cache's ──

    [Test]
    public async Task AChannelsEmptyBuffer_IsTheSetting()
    {
        Ctx.Setting.Set($"{App.Module("channel")!["set"]!.Address}.buffer", 4321);

        var result = await Run(Empty, "channel.set(Name=\"log\", Goal=output.write(Data=\"a\"), Buffer=%n%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        var channel = (global::app.channel.type.goal.@this)App.actor.list.User.Channel.Get("log")!;
        await Assert.That(channel.Buffer.ToInt64()).IsEqualTo(4321);
    }

    [Test]
    public async Task AChannelsBuffer_IsWhatItsVariableHolds()
    {
        var result = await Run("variable.set(Name=%b%, Value=4321)",
            "channel.set(Name=\"log\", Goal=output.write(Data=\"a\"), Buffer=%b%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        var channel = (global::app.channel.type.goal.@this)App.actor.list.User.Channel.Get("log")!;
        await Assert.That(channel.Buffer.ToInt64()).IsEqualTo(4321);
    }

    [Test]
    public async Task ACachesEmptyKey_IsTheSetting()
    {
        Ctx.Setting.Set($"{App.Module("on")!["cache"]!.Address}.key", "kept");

        var result = await Run(Empty, "math.add(A=1, B=1); on.cache(Duration=\"1m\", Key=\"kept\")",
            "math.add(A=5, B=5); on.cache(Duration=\"1m\", Key=%n%); variable.set(Name=%sum%, Value=%!data%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("sum")).IsEqualTo("2").Because("what is kept under the setting's key");
    }

    [Test]
    public async Task ACachesEmptyKey_WithNoSetting_IsRefused()
    {
        var result = await Run(Empty, "math.add(A=1, B=1); on.cache(Duration=\"1m\", Key=%n%)");

        await Assert.That(result.Error?.Key).IsEqualTo("CacheKeyEmpty").Because(Why(result));
    }

    // ── nothing before it is read ──

    // error.throw hands a thrown error on before it looks at its Key
    [Test]
    public async Task AnOptionTheActionNeverReads_IsNeverRead()
    {
        var read = 0;
        await Ctx.Variable.Set("boom", new global::app.error.@this("boom", "Boom", 400));
        var throws = await Goal("Throws", "error.throw(Data=%boom%, Key=%key%)");
        var reads = await Goal("Reads", "error.throw(Message=\"m\", Key=%key%)");
        await Ctx.Variable.Set(new global::app.data.@this("key",
            new global::app.type.item.computed(_ => { read++; return null; }, App.type.list["item"]), context: Ctx));

        var unread = await throws.Start(Ctx);

        await Assert.That(unread.Error!.Key).IsEqualTo("Boom");
        await Assert.That(read).IsEqualTo(0);

        var asked = await reads.Start(Ctx);

        await Assert.That(asked.Error!.Key).IsEqualTo("error").Because("the variable holds nothing: the default");
        await Assert.That(read).IsGreaterThan(0);
    }
}
