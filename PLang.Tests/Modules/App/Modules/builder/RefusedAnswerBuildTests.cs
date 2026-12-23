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

    // what the decider scores at 0.99, and the writer's one answer, repeated as often as it is asked
    private string[] _certain = [];
    private string _answer = "";
    // the ids of the questions of each exchange with the decider, and how often the writer was asked
    private readonly List<List<string>> _asked = new();
    private int _written;

    public RefusedAnswerBuildTests()
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_root, ".build"));
        System.IO.File.WriteAllText(System.IO.Path.Combine(_root, ".build", "app.pr"),
            System.Text.Json.JsonSerializer.Serialize(new { Id = System.Guid.NewGuid().ToString(), Created = System.DateTime.UtcNow }, global::app.Utils.Json.CamelCaseIndented));
        _app = global::PLang.Tests.Parent.App(_root).Testing().Building();
        LlmTestHelper.SetupMockHttp(_app).Handler = async request => request.RequestUri!.AbsolutePath.Contains("systemone")
            ? Decide(JsonNode.Parse(await request.Content!.ReadAsStringAsync())!["questions"]!.AsObject())
            : Write();
        _app.actor.list.System.Context.Setting.Set("app.module.llm.decider.setting.key", "test");
    }

    public async System.Threading.Tasks.ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        System.IO.Directory.Delete(_root, true);
    }

    // certain of what the test names, no to anything else; a choice takes none
    private System.Net.Http.HttpResponseMessage Decide(JsonObject questions)
    {
        _asked.Add(questions.Select(q => q.Key).ToList());
        var answers = new JsonObject();
        foreach (var (id, question) in questions)
            answers[id] = question!["type"]!.GetValue<string>() == "noul"
                ? new JsonObject { ["type"] = "noul", ["noul"] = _certain.Contains(id) ? 0.99 : 0.03 }
                : new JsonObject { ["type"] = "choice", ["choice"] = "none", ["confidence"] = 0.9 };
        return LlmTestHelper.JsonResponse(new JsonObject { ["answers"] = answers, ["usage"] = new JsonObject() }.ToJsonString());
    }

    // a writer asked for ever is stopped, so a build that goes round ends
    private System.Net.Http.HttpResponseMessage Write()
        => ++_written > 6
            ? LlmTestHelper.JsonResponse("""{"error":{"message":"asked too often"}}""", System.Net.HttpStatusCode.BadRequest)
            : LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse(_answer));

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

    // what the decider denies, written again by the writer: asked after each answer, and after one retry its step alone
    // is left broken
    [Test]
    [Arguments("goal.call(Name=\"Flaky\"); on.error(RetryCount=7, Ignore=true)", "s0_on.error.RetryCount=7")]
    [Arguments("goal.call(Name=\"Flaky\"); on.error(Recovery=[variable.clear()])", "s0_@recovery.variable.clear")]
    public async Task ADeniedAnswerWrittenAgain_LeavesItsStepBroken_AndTheOthersBuilt(string code, string question)
    {
        _certain = ["s0_goal.call", "s0_on.error", "s1_output.write"];
        _answer = $"[0] {code}\n[1] output.write(Data=\"b\")";

        var built = await Build("Start\n- call Flaky, on error retry, ignore\n- write out \"b\"\n");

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
        _answer = "[0] output.write(Data=\"b\")";

        var built = await Build("Start\n- write out \"b\"\n");

        await built.IsSuccess();
        await Assert.That(_written).IsEqualTo(1);
        await Assert.That(_asked.Count).IsEqualTo(1);
        await Assert.That(Steps()![0]!["code"]!.AsArray().Count).IsEqualTo(1);
    }
}
