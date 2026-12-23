using PLang.Tests.App.Modules.llm;
using System.Text.Json.Nodes;

namespace PLang.Tests.App.Modules.builder;

/// <summary>
/// A whole build of one goal by the builder's own goals (<c>/system/builder/Build</c>), its decider and its writer
/// answered here: what is asked, how often the writer is, and what the goal's .pr holds when an answer is refused.
/// </summary>
public class RefusedAnswerBuildTests : System.IAsyncDisposable
{
    private readonly string _root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "refused-" + System.Guid.NewGuid().ToString("N")[..8]);
    private readonly global::app.@this _app;

    // what the decider scores at 0.99, what it chooses, and the questions it is down for
    private string[] _certain = [];
    private Dictionary<string, string> _choice = new();
    private string[] _down = [];
    // the writer's answers in the order it is asked, the last repeated as often as it is asked after
    private string[] _answer = [];
    // the ids of the questions of each exchange with the decider; what the writer was sent, and how often
    private readonly List<List<string>> _asked = new();
    private readonly List<string> _sent = new();
    private int _written;

    public RefusedAnswerBuildTests()
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_root, ".build"));
        System.IO.File.WriteAllText(System.IO.Path.Combine(_root, ".build", "app.pr"),
            System.Text.Json.JsonSerializer.Serialize(new { Id = System.Guid.NewGuid().ToString(), Created = System.DateTime.UtcNow }, global::app.Utils.Json.CamelCaseIndented));
        _app = global::PLang.Tests.Parent.App(_root).Testing().Building();
        LlmTestHelper.SetupMockHttp(_app).Handler = async request => request.RequestUri!.AbsolutePath.Contains("systemone")
            ? Decide(JsonNode.Parse(await request.Content!.ReadAsStringAsync())!["questions"]!.AsObject())
            : Write(await request.Content!.ReadAsStringAsync());
        _app.actor.list.System.Context.Setting.Set("app.module.llm.decider.setting.key", "test");
    }

    public async System.Threading.Tasks.ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        System.IO.Directory.Delete(_root, true);
    }

    // certain of what the test names, no to anything else; a choice takes what the test names, else none
    private System.Net.Http.HttpResponseMessage Decide(JsonObject questions)
    {
        _asked.Add(questions.Select(q => q.Key).ToList());
        if (_asked[^1].Any(_down.Contains))
            return LlmTestHelper.JsonResponse("""{"error":{"message":"decider is down"}}""", System.Net.HttpStatusCode.BadRequest);
        var answers = new JsonObject();
        foreach (var (id, question) in questions)
            answers[id] = question!["type"]!.GetValue<string>() == "noul"
                ? new JsonObject { ["type"] = "noul", ["noul"] = _certain.Contains(id) ? 0.99 : 0.03 }
                : new JsonObject { ["type"] = "choice", ["choice"] = _choice.GetValueOrDefault(id, "none"), ["confidence"] = 0.99 };
        return LlmTestHelper.JsonResponse(new JsonObject { ["answers"] = answers, ["usage"] = new JsonObject() }.ToJsonString());
    }

    // a writer asked for ever is stopped, so a build that goes round ends
    private System.Net.Http.HttpResponseMessage Write(string request)
    {
        _sent.Add(request);
        return ++_written > 6
            ?LlmTestHelper.JsonResponse("""{"error":{"message":"asked too often"}}""", System.Net.HttpStatusCode.BadRequest)
            : LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse(_answer[System.Math.Min(_written, _answer.Length) - 1]));
    }

    private async Task<global::app.data.@this> Build(string source)
    {
        System.IO.File.WriteAllText(System.IO.Path.Combine(_root, "Start.goal"), source);
        return await _app.build!.Start(_app.actor.list.System.Context);
    }

    // the built goal's steps, as its .pr writes them; null when none was saved
    private JsonArray? Steps()
    {
        var pr = System.IO.Path.Combine(_root, ".build", "start.pr");
        return System.IO.File.Exists(pr) ? JsonNode.Parse(System.IO.File.ReadAllText(pr))!["step"]!.AsArray() : null;
    }

    private const string Flaky = "Start\n- call Flaky, on error retry, ignore\n- write out \"b\"\n";
    private const string Asks = "[0] goal.call(Name=\"Flaky\"); on.error(RetryCount=7, Ignore=true)\n[1] output.write(Data=\"b\")";
    private const string RetryId = "s0_on.error.RetryCount=7";

    // what the decider confirms is the step's: the writer is asked once and its code is saved
    [Test]
    public async Task AConfirmedAnswer_IsSaved_TheWriterAskedOnce()
    {
        _certain = ["s0_goal.call", "s0_on.error", "s1_output.write", RetryId, "s0_@recovery.variable.clear"];
        _answer = ["[0] goal.call(Name=\"Flaky\"); on.error(RetryCount=7, Recovery=[variable.clear()])\n[1] output.write(Data=\"b\")"];

        var built = await Build(Flaky);

        await built.IsSuccess();
        await Assert.That(_written).IsEqualTo(1);
        await Assert.That(_asked.Count(ids => ids.Contains(RetryId) && ids.Contains("s0_@recovery.variable.clear"))).IsEqualTo(1);
        var code = Steps()![0]!["code"]!.ToJsonString();
        await Assert.That(code).Contains("RetryCount");
        await Assert.That(code).Contains("clear");
        await Assert.That(Steps()![0]!["error"]).IsNull();
    }

    // a decider that is down when it is asked to confirm refuses nothing: the writer isn't asked again, and the goal's
    // build ends with the decider's error
    [Test]
    public async Task ADeciderDownWhileItConfirms_EndsTheBuild_TheWriterAskedOnce()
    {
        _certain = ["s0_goal.call", "s0_on.error", "s1_output.write"];
        _down = [RetryId];
        _answer = [Asks];

        var built = await Build(Flaky);

        await built.IsFailure();
        await Assert.That(built.Error!.Message).Contains("decider is down");
        await Assert.That(_written).IsEqualTo(1);
        await Assert.That(Steps()).IsNull();
    }

    // an error and every cause it holds, however deep
    private static IEnumerable<global::app.error.@this> Causes(global::app.error.@this error)
        => error.list.SelectMany(Causes).Prepend(error);

    // the same after one refusal, while the second answer is confirmed: the step that built is saved, the other says what
    // was not confirmed, and the build's error holds the decider's
    [Test]
    public async Task ADeciderDownWhileItConfirmsTheRetry_LeavesTheStepBroken_SayingWhatWasNotConfirmed()
    {
        _certain = ["s0_goal.call", "s0_on.error", "s1_output.write"];
        _down = [RetryId];
        _answer = ["[1] output.write(Data=\"b\")", Asks];   // step 0 has no entry

        var built = await Build(Flaky);

        await built.IsFailure();
        await Assert.That(_written).IsEqualTo(2);
        await Assert.That(built.Error!.Key).IsEqualTo("StepsBroken");
        await Assert.That(Causes(built.Error).Any(cause => cause.Message.Contains("decider is down"))).IsTrue();
        await Assert.That(Steps()![0]!["error"]!["message"]!.GetValue<string>()).Contains("was not confirmed");
        await Assert.That(Steps()![0]!["error"]!["list"]![0]!["message"]!.GetValue<string>()).Contains("your answer writes 7");
        await Assert.That(Steps()![1]!["code"]!.AsArray().Count).IsEqualTo(1);
    }

    // a query whose answer goes nowhere, and whose list has no name to write it back to, is refused as any answer is: the
    // writer is told which steps, all at once, and its next answer is taken
    [Test]
    public async Task AQueryWithNowhereToWriteItsAnswer_IsRefused_AndItsRetryTaken()
    {
        _certain = ["s0_output.write", "s1_output.write"];
        _choice = new() { ["s0_@module"] = "list", ["s0_list"] = "query", ["s1_@module"] = "list", ["s1_list"] = "query" };
        string Sorts(string data) => $"[0] list.query(List=[3, 1, 2], Query={{order: {{}}}}); output.write(Data={data})\n"
            + $"[1] list.query(List=[3, 1, 2], Query={{order: {{}}}}); output.write(Data={data})";
        _answer = [Sorts("[3, 1, 2]"), Sorts("%!data%")];

        var built = await Build("Start\n- sort [3, 1, 2] and write it out\n- again, sort [3, 1, 2] and write it out\n");

        await built.IsSuccess();
        await Assert.That(_sent[^1].Contains("Steps 0, 1 were refused")).IsTrue();
        await Assert.That(_written).IsEqualTo(2);
        foreach (var step in Steps()!) await Assert.That(step!["code"]!.AsArray().Count).IsEqualTo(2);
    }

    // refused beside a step refused for something else: the writer is told of both at once, as it is asked again only once
    [Test]
    public async Task AQueryWithNowhereToWriteItsAnswer_IsRefusedBesideAnotherStep()
    {
        _certain = ["s0_output.write", "s1_output.write"];
        _choice = new() { ["s1_@module"] = "list", ["s1_list"] = "query" };
        string Sorts(string data) => $"[1] list.query(List=[3, 1, 2], Query={{order: {{}}}}); output.write(Data={data})";
        _answer = [Sorts("[3, 1, 2]"), "[0] output.write(Data=\"b\")\n" + Sorts("%!data%")];   // step 0 has no entry at first

        var built = await Build("Start\n- write out \"b\"\n- sort [3, 1, 2] and write it out\n");

        await built.IsSuccess();
        await Assert.That(_sent[^1].Contains("Steps 0, 1 were refused")).IsTrue();
        await Assert.That(_written).IsEqualTo(2);
    }

    // written again the same way, each is left broken, saying why
    [Test]
    public async Task AQueryWithNowhereToWriteItsAnswer_WrittenAgain_LeavesItsStepBroken()
    {
        _certain = ["s1_output.write"];
        _choice = new() { ["s0_@module"] = "list", ["s0_list"] = "query" };
        _answer = ["[0] list.query(List=[3, 1, 2], Query={order: {}})\n[1] output.write(Data=\"b\")"];

        var built = await Build("Start\n- sort [3, 1, 2]\n- write out \"b\"\n");

        await Assert.That(built.Error?.Key).IsEqualTo("StepsBroken");
        await Assert.That(_written).IsEqualTo(2);
        await Assert.That(Steps()![0]!["error"]!.ToJsonString()).Contains("NoWriteBackTarget");
        await Assert.That(Steps()![1]!["code"]!.AsArray().Count).IsEqualTo(1);
    }

    // what the decider denies, written again by the writer: asked after each answer, and after one retry its step alone
    // is left broken
    [Test]
    [Arguments("goal.call(Name=\"Flaky\"); on.error(RetryCount=7, Ignore=true)", "s0_on.error.RetryCount=7")]
    [Arguments("goal.call(Name=\"Flaky\"); on.error(Recovery=[variable.clear()])", "s0_@recovery.variable.clear")]
    public async Task ADeniedAnswerWrittenAgain_LeavesItsStepBroken_AndTheOthersBuilt(string code, string question)
    {
        _certain = ["s0_goal.call", "s0_on.error", "s1_output.write"];
        _answer = [$"[0] {code}\n[1] output.write(Data=\"b\")"];

        var built = await Build(Flaky);

        await built.IsFailure();
        await Assert.That(built.Error!.Key).IsEqualTo("StepsBroken");
        await Assert.That(_written).IsEqualTo(2);
        await Assert.That(_asked.Count(ids => ids.Contains(question))).IsEqualTo(2);
        await Assert.That(Steps()![0]!["error"]).IsNotNull();
        await Assert.That(Steps()![1]!["code"]!.AsArray().Count).IsEqualTo(1);
    }

    // an answer that leaves nothing to ask makes no exchange with the decider after it is written
    [Test]
    public async Task AnAnswerWithNothingToAsk_AsksNoOne()
    {
        _certain = ["s0_output.write"];
        _answer = ["[0] output.write(Data=\"b\")"];

        var built = await Build("Start\n- write out \"b\"\n");

        await built.IsSuccess();
        await Assert.That(_written).IsEqualTo(1);
        await Assert.That(_asked.Count).IsEqualTo(1);
        await Assert.That(Steps()![0]!["code"]!.AsArray().Count).IsEqualTo(1);
    }
}
