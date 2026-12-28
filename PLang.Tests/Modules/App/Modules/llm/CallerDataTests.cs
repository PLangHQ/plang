using System.Text.Json.Nodes;
using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.llm;

/// <summary>
/// A goal that something other than a step calls has a <c>%!data%</c> of its own, first what it is handed: an llm
/// query's validator, its goal on a tool call, a tool the model calls, and a request's goal for each chunk and for
/// progress.
/// </summary>
public class CallerDataTests : NeverSetFixture
{
    private const string Before = "made-up-line-4417";
    private const string ReadA = "file.read(Path=\"a.txt\")";
    private const string Asks = "llm.query(Message=[{Role: \"user\", Content: \"judge\"}]";

    private readonly List<string> _asked = [];

    public CallerDataTests() => System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, "a.txt"), Before);

    private void Model(params string[] responses)
    {
        var at = 0;
        LlmTestHelper.SetupMockHttp(App).Handler = async request =>
        {
            _asked.Add(request.Content == null ? "" : await request.Content.ReadAsStringAsync());
            return LlmTestHelper.JsonResponse(responses[Math.Min(at++, responses.Length - 1)]);
        };
    }

    private static string Says(string content) => LlmTestHelper.MakeCompletionResponse(content);

    // what the user's message of the nth request says
    private string Said(int request) => string.Join("\n", JsonNode.Parse(_asked[request])!["messages"]!.AsArray()
        .Where(m => m!["role"]!.GetValue<string>() == "user").Select(m => m!["content"]?.ToJsonString() ?? "no content"));

    private async Task Succeeds(params string[] steps)
    {
        var result = await Run(steps);
        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    // ── 50: a retry after the validator has run steps of its own ──

    [Test]
    public async Task ARetryAfterAValidatorRanStepsOfItsOwn_SendsWhatTheFirstTrySent()
    {
        Model(Says("bad"), Says("good"));
        await Goal("Check", "output.write(Data=\"checked;\")",
            "condition.if(Left=%response%, Operator=\"==\", Right=\"bad\") { error.throw(Message=\"no good\") }");
        await Goal("Fix", "output.write(Data=\"fixing;\")");
        Listen();

        await Succeeds(ReadA,
            "llm.query(Message=[{Role: \"user\", Content: %!data%}], OnValidateResponse=goal.call(Name=\"Check\"), Limit={retry: 0}); on.error(Recovery=[goal.call(Name=\"Fix\")], RetryCount=1, Order=\"GoalFirst\")");

        await Assert.That(Output).Contains("checked;").And.Contains("fixing;");
        await Assert.That(_asked.Count).IsEqualTo(2);
        await Assert.That(Said(0)).Contains(Before);
        await Assert.That(Said(1)).IsEqualTo(Said(0));
    }

    // ── 51: the validator's own %!data% ──

    [Test]
    public async Task FirstInAValidator_DataIsTheAnswerItJudges()
    {
        Model(Says("the-judged-answer"));
        await Goal("Check", "output.write(Data=%!data%)");
        Listen();

        await Succeeds(ReadA, Asks + ", OnValidateResponse=goal.call(Name=\"Check\"))");

        await Assert.That(Output).Contains("the-judged-answer").And.DoesNotContain(Before);
    }

    [Test]
    public async Task AfterAValidatorRefused_TheProgramsData_IsAsItWas()
    {
        Model(Says("bad"));
        await Goal("Check", "output.write(Data=\"checked;\")", "error.throw(Message=\"no good\")");
        Listen();

        await Succeeds(ReadA,
            Asks + ", OnValidateResponse=goal.call(Name=\"Check\"), Limit={retry: 0}); on.error(Recovery=[output.write(Data=%!data%)])");

        await Assert.That(Output).Contains("checked;").And.Contains(Before);
    }

    // ── 52: a tool, and the goal on a tool call ──

    // the program's %!data% is a text, and its query has a tool the model calls once. Formal can't say a list of
    // tools, so the query is made here
    private async Task AsksWithATool(string? onToolCall = null)
    {
        Model(LlmTestHelper.MakeToolCallResponse(("call_1", "GetData", "{\"id\":4242}")), Says("done"));
        await Ctx.Variable.Set("!data", Before);

        var action = new global::app.module.llm.query(Ctx)
        {
            Message = new List<global::app.module.llm.type.message.@this> { new() { Role = "user", Content = "use it" } }
                .ToListData<global::app.module.llm.type.message.@this>(Ctx),
            Tool = new List<global::app.goal.step.action.@this> { global::PLang.Tests.Shared.Make.Call(Ctx, "GetData", ("id", 0)) }
                .ToListData(Ctx),
            OnToolCall = onToolCall == null ? (global::app.data.@this<global::app.goal.step.action.@this>?)null :global::PLang.Tests.Shared.Make.Call(Ctx, onToolCall),
        };
        await action.Attach(null, Ctx);
        var result = await action.Start();
        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    [Test]
    public async Task FirstInAToolTheModelCalls_DataIsTheArguments()
    {
        await Goal("GetData", "output.write(Data=%!data.id%)");
        Listen();

        await AsksWithATool();

        await Assert.That(Output).Contains("4242");
    }

    [Test]
    public async Task FirstInTheGoalOnAToolCall_DataIsWhatTheGoalIsHanded()
    {
        await Goal("GetData", "output.write(Data=\"got;\")");
        await Goal("Log", "variable.set(Name=%seen%, Value=%!data%)", "output.write(Data=%seen.name%)",
            "output.write(Data=%seen.status%)");
        Listen();

        await AsksWithATool("Log");

        await Assert.That(Output).Contains("GetData").And.Contains("starting").And.Contains("completed");
    }

    // ── 54: a goal a step calls, failing once ──

    [Test]
    public async Task ARetriedCall_WhoseGoalRanStepsOfItsOwn_GetsTheSameItem()
    {
        await Goal("CheckAll", "output.write(Data=%item%)", "output.write(Data=\"checked;\")",
            "condition.if(Left=%tried%, Operator=\"==\", Right=\"no\") { variable.set(Name=%tried%, Value=\"yes\"); error.throw(Message=\"once\") }");
        await Goal("Fix", "output.write(Data=\"fixing;\")");
        Listen();

        await Succeeds("variable.set(Name=%tried%, Value=\"no\")", ReadA,
            "goal.call(Name=\"CheckAll\", Parameter=[{item: %!data%}]); on.error(Recovery=[goal.call(Name=\"Fix\")], RetryCount=1, Order=\"GoalFirst\")");

        await Assert.That(Output).Contains("fixing;");
        await Assert.That(Output.Split(Before).Length - 1).IsEqualTo(2);
    }

    // ── 55: what a called goal answers stays its own while it runs ──

    [Test]
    public async Task AGoalAStepCalls_ThatFails_LeftNothingInItsCallersData()
    {
        await Goal("Noise", "output.write(Data=\"noise;\")", "error.throw(Message=\"no good\")");
        Listen();

        // a recovery starts with the caller's %!data% as it was
        await Succeeds(ReadA, "goal.call(Name=\"Noise\"); on.error(Recovery=[output.write(Data=%!data%)])");

        await Assert.That(Output).Contains("noise;").And.Contains(Before);
    }

    // the second goal reads what the caller's %!data% is, after the first has answered and before the render has
    [Test]
    public async Task AGoalATemplateCalls_LeftNothingInItsCallersData()
    {
        await Goal("Noise", "output.write(Data=\"noise;\")");
        await Goal("Say", "output.write(Data=%!data%)");
        Listen();

        await Succeeds(ReadA, "ui.render(Template=\"{% callGoal 'Noise' %}{% callGoal 'Say' %}\", IsFile=false)");

        await Assert.That(Output).Contains("noise;").And.Contains(Before);
    }

    // ── 56: a line of a running program ──

    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task FirstForALineOfAProgram_DataIsTheLine()
    {
        await App.GivePrograms();
        await Goal("Heard", "output.write(Data=%!data%)");
        Listen();

        await Succeeds(ReadA,
            "terminal.start(App=\"//bin/sh\", Parameter=[\"-c\", \"echo line-out\"], OnOutput=goal.call(Name=\"Heard\"))");

        await Assert.That(Output).Contains("line-out").And.DoesNotContain(Before);
    }

    // ── 53: a request's goal for each chunk, and for progress ──

    private void Answers(string body) => LlmTestHelper.SetupMockHttp(App).Handler = _ => Task.FromResult(
        new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new System.Net.Http.StringContent(body, System.Text.Encoding.UTF8, "text/plain"),
        });

    // a body that gives its bytes and then drops: the request fails after its goal has run, and its recovery starts
    // with the program's %!data% as it was
    private const string Recovered = "; on.error(Recovery=[output.write(Data=%!data%)])";

    private void AnswersThenDrops(string body, int after = 0) => LlmTestHelper.SetupMockHttp(App).Handler = _ =>
    {
        var content = new System.Net.Http.StreamContent(new Drops(System.Text.Encoding.UTF8.GetBytes(body), after));
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");
        return Task.FromResult(new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = content });
    };

    // its bytes come <paramref name="after"/> this many milliseconds
    private sealed class Drops(byte[] body, int after) : System.IO.MemoryStream(body)
    {
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
        {
            if (Position >= Length) throw new System.IO.IOException("dropped");
            if (Position == 0) await Task.Delay(after, ct);
            return await base.ReadAsync(buffer, ct);
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct)
            => ReadAsync(buffer.AsMemory(offset, count), ct).AsTask();
    }

    [Test]
    public async Task FirstInTheGoalForAChunk_DataIsTheChunk_AndTheProgramsIsAsItWas()
    {
        AnswersThenDrops("first-chunk\nsecond-chunk\n");
        await Goal("Keep", "output.write(Data=%!data%)");
        Listen();

        await Succeeds(ReadA,
            "http.request(Url=\"https://service.example/ask\", OnStream=goal.call(Name=\"Keep\"), Unsigned=true)" + Recovered);

        await Assert.That(Output).Contains("first-chunk").And.Contains("second-chunk").And.Contains(Before);
    }

    [Test]
    public async Task FirstInTheGoalForProgress_DataIsTheProgress_AndTheProgramsIsAsItWas()
    {
        // progress is reported every half second and at the end: the end's carries the failure, so the bytes come late
        // enough for one before it
        AnswersThenDrops("0123456789", after: 700);
        await Goal("Progressed", "output.write(Data=%!data.received%)");
        Listen();

        await Succeeds(ReadA,
            "http.download(Url=\"https://service.example/layer\", OnProgress=goal.call(Name=\"Progressed\"), Unsigned=true)" + Recovered);

        await Assert.That(Output).Contains("10").And.Contains(Before);
    }
}
