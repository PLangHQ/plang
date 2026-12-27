using System.Text.Json.Nodes;
using app.module.llm;
using Dict = global::app.type.item.dict.@this;

namespace PLang.Tests.App.Modules.llm;

/// <summary>test.md stage 4, rows 21 to 23 (108): a request the decision service refuses as too much is asked in two
/// halves, each with the whole state, until it takes them. The service here takes at most <see cref="Most"/>
/// questions.</summary>
public class DeciderHalvesTests : System.IAsyncDisposable
{
    private const int Most = 3;
    private const string State = "This is a plang goal called Start.";

    // the service's refusal of a request that is too much, its whole body as the service sends it
    private const string TooMuch = """{"detail":{"error_type":"max_tokens_exceeded"}}""";
    // another refusal, made up in the same shape
    private const string WrongKey = """{"detail":{"error_type":"invalid_api_key"}}""";

    private readonly string _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "decider-halves-" + System.Guid.NewGuid().ToString("N")[..8]);
    private readonly global::app.@this _app;
    private readonly MockHttpMessageHandler _handler;
    // each request's body, and the ids of those the service answered
    private readonly List<JsonObject> _sent = [];
    private readonly List<string> _answered = [];
    // what the service says to a request, when not by its size
    private System.Func<List<string>, string?> _refuses = ids => ids.Count > Most ? TooMuch : null;

    public DeciderHalvesTests()
    {
        System.IO.Directory.CreateDirectory(_dir);
        _app = global::PLang.Tests.Parent.App(_dir).Testing();
        _handler = LlmTestHelper.SetupMockHttp(_app);
        Ctx.Setting.Set("app.module.llm.decider.setting.key", LlmTestHelper.Key);
        _handler.Handler = async request =>
        {
            var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync())!.AsObject();
            _sent.Add(body);
            var ids = body["questions"]!.AsObject().Select(question => question.Key).ToList();
            if (_refuses(ids) is { } refusal)
                return LlmTestHelper.JsonResponse(refusal, System.Net.HttpStatusCode.BadRequest);
            _answered.AddRange(ids);
            var answers = new JsonObject();
            foreach (var id in ids) answers[id] = new JsonObject { ["type"] = "noul", ["noul"] = Noul(id) };
            // each question costs 100 in and 10 out, so a sum over the requests says which were counted
            var usage = new JsonObject { ["input_tokens"] = 100 * ids.Count, ["output_tokens"] = 10 * ids.Count };
            return LlmTestHelper.JsonResponse(new JsonObject
                { ["answers"] = answers, ["model"] = "jev-1.14.0", ["usage"] = usage }.ToJsonString());
        };
    }

    public async System.Threading.Tasks.ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        if (System.IO.Directory.Exists(_dir)) System.IO.Directory.Delete(_dir, true);
    }

    private global::app.actor.context.@this Ctx => _app.actor.list.System.Context;

    // q0 is answered 0.1, q1 0.2, and so on: an answer under the wrong id shows
    private static double Noul(string id) => (int.Parse(id[1..]) + 1) / 10.0;

    private static string[] Ids(int count) => Enumerable.Range(0, count).Select(at => "q" + at).ToArray();

    private async Task<global::app.data.@this<Dict>> Ask(int count)
    {
        var questions = Ids(count).ToDictionary(id => id, id => (object?)new Dictionary<string, object?>
            { ["type"] = "noul", ["instructions"] = $"Does step {id[1..]} use the file module?" });
        var action = new decider(Ctx)
        {
            State = new global::app.data.@this<global::app.type.item.text.@this>("", State, context: Ctx),
            Question = new global::app.data.@this<Dict>("", (Dict)global::app.type.item.@this.Create(questions, Ctx), context: Ctx)
        };
        await action.Attach(null, Ctx);
        return await action.Start();
    }

    // ── 21 ──

    [Test]
    public async Task S421_TooMuch_IsAskedInHalves_AndEveryQuestionIsAnsweredOnceUnderItsId()
    {
        var result = await Ask(8);

        await result.IsSuccess();
        await Assert.That(string.Join(",", _answered.OrderBy(id => id))).IsEqualTo(string.Join(",", Ids(8)));
        var answers = (await result.Value())!;
        foreach (var id in Ids(8))
        {
            var noul = await (await answers.Get(id, Ctx)!.Get("noul")).Value();
            await Assert.That(noul!.ToString()).IsEqualTo(Noul(id).ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    [Test]
    public async Task S421_EachHalfHasTheWholeState_AndUsageIsTheSum()
    {
        var result = await Ask(8);

        await result.IsSuccess();
        await Assert.That(_sent.Count).IsGreaterThan(1);
        foreach (var body in _sent)
        {
            await Assert.That(body["state"]!.GetValue<string>()).IsEqualTo(State);
            await Assert.That(body["model"]!.GetValue<string>()).IsEqualTo("jev-latest");
        }
        // a request the service took counted its questions: the sum of them is every question, once
        var usage = new global::app.data.@this("usage", result.Properties["usage"], parent: result);
        await Assert.That((await (await usage.Get("input_tokens")).Value())!.ToString()).IsEqualTo("800");
        await Assert.That((await (await usage.Get("output_tokens")).Value())!.ToString()).IsEqualTo("80");
    }

    // ── 22 ──

    [Test]
    public async Task S422_OneQuestionAloneThatIsTooMuch_IsTheServicesError_AskedOnce()
    {
        _refuses = _ => TooMuch;

        var result = await Ask(1);

        await result.IsFailure();
        await Assert.That(result.Error!.ToString()).Contains("max_tokens_exceeded");
        await Assert.That(_sent.Count).IsEqualTo(1);
    }

    [Test] // one that no half can carry ends the whole ask, with the service's error
    public async Task S422_OneTooMuchAmongOthers_IsTheServicesError()
    {
        _refuses = ids => ids.Count > Most || ids.Contains("q5") ? TooMuch : null;

        var result = await Ask(8);

        await result.IsFailure();
        await Assert.That(result.Error!.ToString()).Contains("max_tokens_exceeded");
        // down to q5 by itself, and no further: 8 questions have no more than 15 halves
        await Assert.That(_sent.Count(body => body["questions"]!.AsObject().Select(question => question.Key).SequenceEqual(["q5"]))).IsEqualTo(1);
        await Assert.That(_sent.Count).IsLessThanOrEqualTo(15);
    }

    [Test]
    public async Task S422_AnotherRefusal_IsTheServicesError_AndNothingIsAskedAgain()
    {
        _refuses = _ => WrongKey;

        var result = await Ask(8);

        await result.IsFailure();
        await Assert.That(result.Error!.ToString()).Contains("invalid_api_key");
        await Assert.That(_sent.Count).IsEqualTo(1);
    }

    // ── 23 ──

    [Test]
    public async Task S423_WhatFits_IsAskedInOneRequest_AsItIs()
    {
        var result = await Ask(Most);

        await result.IsSuccess();
        await Assert.That(_sent.Count).IsEqualTo(1);
        await Assert.That(_sent[0].Select(field => field.Key).Order()).IsEquivalentTo(new[] { "model", "questions", "state" });
        await Assert.That(string.Join(",", _sent[0]["questions"]!.AsObject().Select(question => question.Key))).IsEqualTo(string.Join(",", Ids(Most)));
        await Assert.That(_sent[0]["questions"]!["q1"]!["instructions"]!.GetValue<string>()).IsEqualTo("Does step 1 use the file module?");
    }
}
