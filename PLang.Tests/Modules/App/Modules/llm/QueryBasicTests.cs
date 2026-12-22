using System.Text.Json;
using app.actor.context;
using app.type.item.variable;
using app.module.code;
using app.module.llm;
using app.module.llm.code;
using PLangEngine = global::app.@this;

namespace PLang.Tests.App.Modules.llm;

/// <summary>
/// Tests basic llm.query behavior: simple messages, model override, error handling,
/// and response property population. Uses MockHttpMessageHandler to control API responses.
/// </summary>
public class QueryBasicTests
{
    private string _tempDir = null!;
    private PLangEngine _app = null!;
    private MockHttpMessageHandler _handler = null!;

    [Before(Test)]
    public void Setup()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang_test_llm_basic_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_tempDir);
        _app = global::PLang.Tests.Parent.App(_tempDir).Testing().Compact();
        _handler = LlmTestHelper.SetupMockHttp(_app);
    }

    [After(Test)]
    public async Task Cleanup()
    {
        try
        {
            await _app.DisposeAsync();
            if (System.IO.Directory.Exists(_tempDir))
                System.IO.Directory.Delete(_tempDir, true);
        }
        catch { /* best effort cleanup */ }
    }

    private global::app.actor.context.@this Ctx => _app.actor.list.System.Context;

    #region Happy Path

    [Test]
    public async Task Query_SimpleMessage_ReturnsContentAsDataValue()
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse("Hello world")));

        var action = LlmTestHelper.MakeQuery(Ctx);
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("Hello world");
    }

    [Test]
    public async Task Query_ModelParameter_OverridesDefault()
    {
        _handler.Handler = async req =>
        {
            var body = await req.Content!.ReadAsStringAsync();
            var json = JsonDocument.Parse(body);
            var model = json.RootElement.GetProperty("model").GetString();
            return LlmTestHelper.JsonResponse(
                LlmTestHelper.MakeCompletionResponse("ok", model: model!));
        };

        var action = LlmTestHelper.MakeQuery(Ctx);
        action = new query(Ctx) { Message = action.Message,
            Model = (global::app.type.item.text.@this)"gpt-4o"
        };
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsSuccess();
        // Verify model was sent to API
        var reqBody = await _handler.LastRequest!.Content!.ReadAsStringAsync();
        await Assert.That(reqBody).Contains("gpt-4o");
    }

    [Test]
    public async Task Query_TemperatureAndTokenLimit_SentToApi()
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse("ok")));

        var action = new query(Ctx) { Message = new List<LlmMessage>
            {
                new LlmMessage { Role = "user", Content = "test" }
            }.ToListData<LlmMessage>(Ctx),
            Temperature = (global::app.type.item.number.@this)0.7,
            Limit = new global::app.module.llm.type.limit.@this(2000, 10, 0)
        };
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsSuccess();
        var reqBody = await _handler.LastRequest!.Content!.ReadAsStringAsync();
        await Assert.That(reqBody).Contains("0.7");
        await Assert.That(reqBody).Contains("2000");
    }

    // A query that gives no temperature sends none: the model's own default applies (a model may take no other)
    [Test]
    public async Task Query_TemperatureLeftOut_SendsNoTemperature()
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse("ok")));

        var action = LlmTestHelper.MakeQuery(Ctx);
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsSuccess();
        var reqBody = System.Text.Json.Nodes.JsonNode.Parse(await _handler.LastRequest!.Content!.ReadAsStringAsync())!.AsObject();
        await Assert.That(reqBody.ContainsKey("temperature")).IsFalse();
    }

    // A query that gives temperature 0 sends 0: a given zero is a value, not one left out
    [Test]
    public async Task Query_TemperatureZero_SendsZero()
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse("ok")));

        var action = new query(Ctx) { Message = new List<LlmMessage>
            {
                new LlmMessage { Role = "user", Content = "test" }
            }.ToListData<LlmMessage>(Ctx),
            Temperature = (global::app.type.item.number.@this)0.0
        };
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsSuccess();
        var reqBody = System.Text.Json.Nodes.JsonNode.Parse(await _handler.LastRequest!.Content!.ReadAsStringAsync())!.AsObject();
        await Assert.That(reqBody["temperature"]!.GetValue<double>()).IsEqualTo(0.0);
    }

    // A query with a tool sends reasoning_effort none: Chat Completions takes tool calls only with it
    [Test]
    public async Task Query_WithATool_SendsReasoningEffortNone()
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse("ok")));

        var action = new query(Ctx) { Message = new List<LlmMessage>
            {
                new LlmMessage { Role = "user", Content = "go" }
            }.ToListData<LlmMessage>(Ctx),
            Tool = new List<global::app.goal.step.action.@this>
            {
                Make.Call(Ctx, "Echo")
            }.ToListData(Ctx)
        };
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsSuccess();
        var reqBody = System.Text.Json.Nodes.JsonNode.Parse(await _handler.LastRequest!.Content!.ReadAsStringAsync())!.AsObject();
        await Assert.That(reqBody.ContainsKey("tools")).IsTrue();
        await Assert.That(reqBody["reasoning_effort"]!.GetValue<string>()).IsEqualTo("none");
    }

    // A query with no tool sends no reasoning_effort: the model's own applies
    [Test]
    public async Task Query_WithoutATool_SendsNoReasoningEffort()
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse("ok")));

        var action = LlmTestHelper.MakeQuery(Ctx);
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsSuccess();
        var reqBody = System.Text.Json.Nodes.JsonNode.Parse(await _handler.LastRequest!.Content!.ReadAsStringAsync())!.AsObject();
        await Assert.That(reqBody.ContainsKey("reasoning_effort")).IsFalse();
    }

    // A query that leaves its limit out sends the limit's own default.
    [Test]
    public async Task Query_LimitLeftOut_SendsItsDefaultTokens()
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse("ok")));

        var action = new query(Ctx) { Message = new List<LlmMessage>
            {
                new LlmMessage { Role = "user", Content = "test" }
            }.ToListData<LlmMessage>(Ctx) };
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsSuccess();
        var reqBody = await _handler.LastRequest!.Content!.ReadAsStringAsync();
        await Assert.That(reqBody).Contains("\"max_completion_tokens\":16000");
    }

    #endregion

    #region Error Handling

    [Test]
    public async Task Query_ApiError4xx_ReturnsDataFromError()
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse("{\"error\":{\"message\":\"Bad request\"}}", System.Net.HttpStatusCode.BadRequest));

        var action = LlmTestHelper.MakeQuery(Ctx);
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsFailure();
        await Assert.That(result.Error?.Key).IsEqualTo("HttpError");
        await Assert.That(result.Error?.Message).Contains("400");
    }

    [Test]
    public async Task Query_ApiError5xx_ReturnsDataFromError()
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse("{\"error\":{\"message\":\"Server error\"}}",
                System.Net.HttpStatusCode.InternalServerError));

        var action = LlmTestHelper.MakeQuery(Ctx);
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsFailure();
        await Assert.That(result.Error?.Key).IsEqualTo("HttpError");
        await Assert.That(result.Error?.Message).Contains("500");
    }

    #endregion

    #region Response Properties

    [Test]
    public async Task Query_ResponseProperties_Populated()
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse(
                LlmTestHelper.MakeCompletionResponse("result text",
                    promptTokens: 15, completionTokens: 25, cachedTokens: 5)));

        var action = LlmTestHelper.MakeQuery(Ctx);
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That((await result.Opened("RawResponse"))?.ToString()).IsEqualTo("result text");
        await Assert.That((await result.Opened("Model"))?.ToString()).IsEqualTo("gpt-6-luna");
        await Assert.That((await result.Opened("PromptTokens"))).IsEqualTo(15);
        await Assert.That((await result.Opened("CompletionTokens"))).IsEqualTo(25);
        await Assert.That((await result.Opened("TotalTokens"))).IsEqualTo(40);
        await Assert.That((await result.Opened("Cached"))).IsEqualTo(false);
        // CachedTokens reaches Properties — wire-up check on the success-exit path.
        await Assert.That((await result.Opened("CachedTokens"))).IsEqualTo(5);
    }

    // Pricing table covers gpt-5.4-{nano,mini,(base)}. A model not on that list
    // produces null Cost — the once-per-Run debug warning fires (covered separately
    // if/when a Debug-channel capture fixture lands).
    [Test]
    public async Task Query_CostNull_WhenNoPricingData()
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse(
                LlmTestHelper.MakeCompletionResponse("ok", model: "claude-99-future")));

        var action = new query(Ctx) { Message = new List<LlmMessage>
            {
                new LlmMessage { Role = "system", Content = "You are helpful" },
                new LlmMessage { Role = "user", Content = "Hello" }
            }.ToListData<LlmMessage>(Ctx),
            Model = new global::app.data.@this<global::app.type.item.text.@this>("Model", "claude-99-future", context: Ctx)
        };
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That((await result.Opened("Cost"))).IsNull();
    }

    // Cost math: prompt_tokens=100, cached_tokens=40, completion_tokens=50 against the default model,
    // gpt-6-luna (input 0.10, cached 0.01, output 0.50 — USD per 1M tokens).
    // Non-cached input bucket = prompt − cached = 60.
    // Cost = (60·0.10 + 40·0.01 + 50·0.50) / 1_000_000.
    // Equality-check (not approx) — the math is pure decimal arithmetic.
    [Test]
    public async Task Query_Cost_PositiveArithmetic_PricedModel()
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse(
                LlmTestHelper.MakeCompletionResponse("ok",
                    promptTokens: 100, completionTokens: 50, cachedTokens: 40,
                    model: "gpt-6-luna")));

        var action = LlmTestHelper.MakeQuery(Ctx);
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsSuccess();
        decimal expected = (60m * 0.10m + 40m * 0.01m + 50m * 0.50m) / 1_000_000m;
        await Assert.That((decimal?)(await result.Opened("Cost"))).IsEqualTo(expected);
        // CachedTokens surfaces on Properties too (F5).
        await Assert.That((await result.Opened("CachedTokens"))).IsEqualTo(40);
    }

    // Longest-prefix-wins. Both "gpt-5.4" and "gpt-5.4-mini" are pricing prefixes;
    // for model "gpt-5.4-mini-2026-03-17" the longer match must take precedence.
    // mini row: input 0.75, cached 0.075, output 4.50.
    // Cost = 1_000_000·0.75 + 1_000_000·4.50, divided by 1_000_000 = 5.25.
    [Test]
    public async Task Query_Cost_LongestPrefixWins_MiniBeatsBase()
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse(
                LlmTestHelper.MakeCompletionResponse("ok",
                    promptTokens: 1_000_000, completionTokens: 1_000_000,
                    model: "gpt-5.4-mini-2026-03-17")));

        // Pricing lookup uses the action's Model; set it to the dated variant.
        var action = new query(Ctx) { Message = new List<LlmMessage>
            {
                new LlmMessage { Role = "system", Content = "You are helpful" },
                new LlmMessage { Role = "user", Content = "Hello" }
            }.ToListData<LlmMessage>(Ctx),
            Model = new global::app.data.@this<global::app.type.item.text.@this>("Model", "gpt-5.4-mini-2026-03-17", context: Ctx)
        };
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsSuccess();
        // 1e6·0.75/1e6 + 1e6·4.50/1e6 = 5.25 exact.
        await Assert.That((decimal?)(await result.Opened("Cost"))).IsEqualTo(5.25m);
    }

    // Cost accumulates across the tool-call retry loop. First response asks for a
    // tool; the second is the final answer. Each call carries its own usage —
    // totalCost is the sum. (Same exit path also surfaces CachedTokens; F5.)
    [Test]
    public async Task Query_Cost_AccumulatesAcrossRetryLoop()
    {
        int callIndex = 0;
        _handler.Handler = _ =>
        {
            callIndex++;
            if (callIndex == 1)
            {
                return Task.FromResult(LlmTestHelper.JsonResponse(
                    LlmTestHelper.MakeToolCallResponse(("call_1", "Echo", "{}"))));
            }
            return Task.FromResult(LlmTestHelper.JsonResponse(
                LlmTestHelper.MakeCompletionResponse("done",
                    promptTokens: 200, completionTokens: 30, cachedTokens: 50,
                    model: "gpt-6-luna")));
        };

        var action = new query(Ctx) { Message = new List<LlmMessage>
            {
                new LlmMessage { Role = "user", Content = "go" }
            }.ToListData<LlmMessage>(Ctx),
            Tool = new List<global::app.goal.step.action.@this>
            {
                Make.Call(Ctx, "Echo")
            }.ToListData(Ctx)
        };
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That(_handler.CallCount).IsEqualTo(2);

        // Call 1 (tool-call response, default usage: 10 prompt, 5 completion, 0 cached):
        //   10·0.10 + 0·0.01 + 5·0.50 = 3.5   (the default model, gpt-6-luna)
        // Call 2 (final, 200 prompt / 30 comp / 50 cached):
        //   150·0.10 + 50·0.01 + 30·0.50 = 30.5
        // Total = 34 / 1_000_000
        decimal call1 = (10m * 0.10m + 0m * 0.01m + 5m * 0.50m) / 1_000_000m;
        decimal call2 = (150m * 0.10m + 50m * 0.01m + 30m * 0.50m) / 1_000_000m;
        await Assert.That((decimal?)(await result.Opened("Cost"))).IsEqualTo(call1 + call2);
        // CachedTokens on the tool-call exit path (F5).
        await Assert.That((await result.Opened("CachedTokens"))).IsEqualTo(50);
    }

    #endregion
}
