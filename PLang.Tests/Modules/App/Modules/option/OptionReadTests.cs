using PLang.Tests.App.Modules.llm;
using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.option;

/// <summary>An option the step gave and that can't be read stops the step, at the moment the action reads it. Whoever
/// checks a step, and doesn't run it, asks without stopping.</summary>
public class OptionReadTests : NeverSetFixture
{
    private const string Unread = "timer.start(Name=%user.timer%)";
    private const string NoTimer = "variable.set(Name=%user%, Value={\"name\": \"a\"})";

    // the name the timer was started under, as its end answers it; nothing started, nothing ends
    private bool IsTimed(string name) => Ctx.GetModuleStatic("timer").ContainsKey(name);

    // ── what a read answers ──

    [Test]
    public async Task ANameThatIsntThere_StopsTheStep_AndStartsNoTimer()
    {
        var result = await Run(NoTimer, Unread);

        await Stops(result, "%user.timer%");
        await Assert.That(IsTimed("default")).IsFalse();
    }

    [Test]
    [Arguments("null", "default")]
    [Arguments("\"work\"", "work")]
    public async Task ANameThatIsThere_IsRead(string value, string name)
    {
        var result = await Run($"variable.set(Name=%user%, Value={{\"timer\": {value}}})", Unread);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(IsTimed(name)).IsTrue();
    }

    // the app builds while the builder's own steps run: they stop as any other's do
    [Test]
    public async Task AStepThatRunsWhileTheAppBuilds_Stops()
    {
        App.Building();

        var result = await Run(NoTimer, Unread);

        await Stops(result, "%user.timer%");
    }

    // ── a clause ──

    [Test]
    [Arguments("Status=%s%", "a status is a code")]
    [Arguments("RetryCount=%s%", "number")]
    [Arguments("RetryCount=1, RetryOver=%s%", "banana")]
    public async Task AnOnErrorThatCantBeRead_LeavesTheStepsError_AndSaysWhyInItsList(string clause, string why)
    {
        var result = await Run("variable.set(Name=%s%, Value=\"banana\")",
            $"error.throw(Message=\"boom\", Key=\"Boom\"); on.error({clause}, Recovery=[variable.set(Name=%handled%, Value=true)])");

        await Assert.That(result.Error!.Key).IsEqualTo("Boom").Because(Why(result));
        await Assert.That(await IsSet("handled")).IsFalse();
        await Assert.That(result.Error.list.Any(error => error.Message.Contains(why))).IsTrue()
            .Because("in its list: " + string.Join(" | ", result.Error.list.Select(error => error.Message)));
    }

    // ── a before event ──

    [Test]
    public async Task ABeforeEvent_ReadsTheOptionsThatCanBeRead()
    {
        await Goal("Check", "output.write(Data=\"<%!data.scope%>\")");
        Listen();

        var result = await Run(NoTimer,
            "on.event(Event=%!app.module.timer.start.on.start%, When=before, Action=goal.call(Name=\"Check\"))",
            "timer.start(Name=%user.timer%, Scope=\"step\")");

        await Assert.That(Output).Contains("<step>");
        await Stops(result, "%user.timer%");
    }

    [Test]
    public async Task ABeforeEvent_ReadingTheOneThatCantBeRead_Fails()
    {
        await Goal("Check", "output.write(Data=%!data.name%)");

        var result = await Run(NoTimer,
            "on.event(Event=%!app.module.timer.start.on.start%, When=before, Action=goal.call(Name=\"Check\"))", Unread);

        await Stops(result, "%user.timer%");
        await Assert.That(IsTimed("default")).IsFalse();
    }

    // ── no action around ──

    private System.IO.MemoryStream Errors(global::app.@this app)
    {
        var written = new System.IO.MemoryStream();
        var channels = app.actor.list.User.Channel;
        channels.Register(new global::app.channel.type.stream.@this(channels, global::app.channel.list.@this.Error, written,
            global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain", Framed = true });
        return written;
    }

    private static string Text(System.IO.MemoryStream written) => System.Text.Encoding.UTF8.GetString(written.ToArray());

    [Test]
    public async Task AtTheAppsStart_TheErrorIsShown()
    {
        await Goal("Start", NoTimer, Unread);
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(Dir, ".build"));
        System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, "Start.goal"), "Start\n- start timer\n");
        System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, ".build", "start.pr"), await Ctx.Pr(App.goal.list.Items().Single(goal => goal.Name == "Start")));
        App.test!.Enabled = false;
        var errors = Errors(App);

        var result = await App.Start();

        await Stops(result, "%user.timer%");
        await Assert.That(Text(errors)).Contains("%user.timer%");
    }

    [Test]
    public async Task InAnEventsCall_TheErrorIsTheStepsAnswer()
    {
        await Goal("Check", "output.write(Data=\"checked\")");

        var result = await Run("variable.set(Name=%p%, Value=\"banana\")",
            "on.event(Event=%!app.module.output.write.on.start%, When=before, Action=goal.call(Name=\"Check\", Actor=%p%))",
            "output.write(Data=\"ran\")");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Message).Contains("banana");
    }

    [Test]
    public async Task InATaskNobodyWaitsFor_TheErrorIsReported()
    {
        await Goal("Work", NoTimer, Unread);
        var errors = Errors(App);

        var result = await Run("goal.call(Name=\"Work\", Parallel=true)");
        await App.actor.list.User.Task.Wait();
        for (var i = 0; i < 100 && Text(errors).Length == 0; i++) await Task.Delay(50);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Text(errors)).Contains("%user.timer%");
    }

    // ── a setting ──

    // the first run judges the step's literals on the handler that then runs, and leaves the error on the option
    [Test]
    public async Task ASettingThatCantBeRead_StopsTheFirstRunAndTheNext_AndNothingIsSent()
    {
        var llm = LlmTestHelper.SetupMockHttp(App);
        var sent = 0;
        llm.Handler = _ =>
        {
            sent++;
            return Task.FromResult(LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse("hello")));
        };
        var goal = await Goal("Start", "variable.set(Name=%!llm.setting.temperature%, Value=\"warm\")",
            "llm.query(Message=[{Role: \"user\", Content: \"hi\"}])");

        var first = await goal.Start(Ctx);
        var second = await goal.Start(Ctx);

        await Assert.That(sent).IsEqualTo(0);
        await Assert.That(first.Success).IsFalse();
        await Assert.That(first.Error!.Message).Contains("number");
        await Assert.That(second.Error?.Message).IsEqualTo(first.Error!.Message);
        await Assert.That(second.Error?.Key).IsEqualTo(first.Error!.Key);
    }
}
