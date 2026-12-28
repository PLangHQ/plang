using app.actor.context;
using app.type.item.variable;
using app.module.llm;
using app.module.llm.code;
using app.goal;
using PLangEngine = global::app.@this;

namespace PLang.Tests.App.Modules.llm;

/// <summary>
/// Tests persistent caching: cache hits, misses, opt-out, tool query exclusion,
/// and hash sensitivity to model/temperature/schema/format.
/// </summary>
public class QueryCacheTests
{
    private string _tempDir = null!;
    private PLangEngine _app = null!;
    private MockHttpMessageHandler _handler = null!;

    [Before(Test)]
    public void Setup()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang_test_llm_cache_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_tempDir);
        _app = global::PLang.Tests.Parent.App(_tempDir).Testing();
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

    [Test]
    public async Task Query_CacheTrue_SecondCallReturnsCached()
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse("cached answer")));

        var action = LlmTestHelper.MakeQuery(Ctx, userText: "cache test");

        await action.Attach(null, Ctx);
        var result1 = await action.Start();
        await result1.IsSuccess();
        await Assert.That(_handler.CallCount).IsEqualTo(1);

        // Second call — should hit cache
        var action2 = LlmTestHelper.MakeQuery(Ctx, userText: "cache test");
        await action2.Attach(null, Ctx);
        var result2 = await action2.Start();

        await result2.IsSuccess();
        await Assert.That(_handler.CallCount).IsEqualTo(1); // No additional HTTP call
        await Assert.That((await result2.Opened("Cached"))).IsEqualTo(true);
    }

    // Data from outside is never a template: an answer holding %name% comes back from the cache as the
    // same text the live call gave — never rendered against the scope that reads it.
    // A query with no temperature and one with temperature 0 are two questions: the second is asked, never answered
    // from the first's cache
    [Test]
    public async Task Query_NoTemperature_AndTemperatureZero_AreEachAsked()
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse("answer")));

        var none = LlmTestHelper.MakeQuery(Ctx, userText: "temperature apart");
        await none.Attach(null, Ctx);
        await (await none.Start()).IsSuccess();

        var zero = new query(Ctx) { Message = new List<LlmMessage>
            {
                new LlmMessage { Role = "system", Content = "You are helpful" },
                new LlmMessage { Role = "user", Content = "temperature apart" }
            }.ToListData<LlmMessage>(Ctx),
            Temperature = (global::app.type.item.number.@this)0.0
        };
        await zero.Attach(null, Ctx);
        var answered = await zero.Start();

        await answered.IsSuccess();
        await Assert.That(_handler.CallCount).IsEqualTo(2);
        await Assert.That((await answered.Opened("Cached"))).IsEqualTo(false);
    }

    // a short answer kept under a small token limit is no answer to the same question with a bigger one
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Query_WithAnotherTokenLimitOrTopP_IsAsked(bool isLimit)
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse("answer")));
        var first = LlmTestHelper.MakeQuery(Ctx, userText: "limits apart");
        await first.Attach(null, Ctx);
        await (await first.Start()).IsSuccess();

        var message = new List<LlmMessage>
        {
            new LlmMessage { Role = "system", Content = "You are helpful" },
            new LlmMessage { Role = "user", Content = "limits apart" }
        }.ToListData<LlmMessage>(Ctx);
        var second = isLimit
            ? new query(Ctx) { Message = message, Limit = new global::app.module.llm.type.limit.@this(32000, 10, 1) }
            : new query(Ctx) { Message = message, TopP = (global::app.type.item.number.@this)0.5 };
        await second.Attach(null, Ctx);
        await (await second.Start()).IsSuccess();

        await Assert.That(_handler.CallCount).IsEqualTo(2);
    }

    [Test]
    public async Task Query_CachedAnswerHoldingAVariable_StaysText()
    {
        const string answer = "[1] output.write(Data=\"hello %name%\")";
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse(answer)));

        var live = LlmTestHelper.MakeQuery(Ctx, userText: "a variable in the answer");
        await live.Attach(null, Ctx);
        var fresh = await live.Start();

        var again = LlmTestHelper.MakeQuery(Ctx, userText: "a variable in the answer");
        await again.Attach(null, Ctx);
        var cached = await again.Start();

        await Assert.That((await cached.Opened("Cached"))).IsEqualTo(true);
        await Assert.That(cached.Type?.Template).IsNull();
        await Assert.That((await cached.Value())?.ToString()).IsEqualTo(answer);
        await Assert.That((await fresh.Value())?.ToString()).IsEqualTo(answer);
    }

    // The model's answer is content from outside: it is born through its type, so `after text create` sees it.
    [Test]
    public async Task Query_TheAnswer_IsABirthOfItsType()
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse("born")));
        var births = 0;
        await Ctx.Actor!.@event.Add(new global::app.@event.code.@this(_app.type.list["text"], "create", global::app.@event.When.after, (_, data, _) => { births++; return Task.FromResult(data); }, Ctx.Actor!, global::app.@event.code.@this.Always));

        var query = LlmTestHelper.MakeQuery(Ctx, userText: "a birth");
        await query.Attach(null, Ctx);
        var answer = await query.Start();

        await answer.IsSuccess();
        await Assert.That((await answer.Value())?.ToString()).IsEqualTo("born");
        await Assert.That(births).IsGreaterThanOrEqualTo(1);
    }

    [Test]
    public async Task Query_CacheTrue_DifferentMessages_CacheMiss()
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse("answer")));

        var action1 = LlmTestHelper.MakeQuery(Ctx, userText: "question 1");
        await action1.Attach(null, Ctx);
        await action1.Start();

        var action2 = LlmTestHelper.MakeQuery(Ctx, userText: "question 2");
        await action2.Attach(null, Ctx);
        await action2.Start();

        await Assert.That(_handler.CallCount).IsEqualTo(2); // Both made HTTP calls
    }

    [Test]
    public async Task Query_CacheFalse_AlwaysCallsApi()
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse("answer")));

        var action = new query(Ctx) { Message = new List<LlmMessage>
            {
                new LlmMessage { Role = "user", Content = "same question" }
            }.ToListData<LlmMessage>(Ctx),
            Cache = Ctx.Choice(global::app.module.cache.type.cache.skip)
        };

        await action.Attach(null, Ctx);
        await action.Start();
        await action.Attach(null, Ctx);
        await action.Start();

        await Assert.That(_handler.CallCount).IsEqualTo(2);
    }

    [Test]
    public async Task Query_CacheTrue_ToolsNonNull_CacheSkipped()
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse("tool result")));

        var action = new query(Ctx) { Message = new List<LlmMessage>
            {
                new LlmMessage { Role = "user", Content = "use tools" }
            }.ToListData<LlmMessage>(Ctx),
            Cache = Ctx.Choice(global::app.module.cache.type.cache.use),
            Tool = new List<global::app.goal.step.action.@this>
            {
                Make.Call(Ctx, "TestTool")
            }.ToListData(Ctx)
        };

        await action.Attach(null, Ctx);
        await action.Start();
        await action.Attach(null, Ctx);
        await action.Start();

        await Assert.That(_handler.CallCount).IsEqualTo(2); // Cache skipped
    }

    [Test]
    public async Task Query_CacheHash_IncludesModelTempSchemaFormat()
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse("answer")));

        // Call with default model
        var action1 = LlmTestHelper.MakeQuery(Ctx, userText: "same");
        await action1.Attach(null, Ctx);
        await action1.Start();

        // Same message but different model — should be cache miss
        var action2 = new query(Ctx) { Message = new List<LlmMessage>
            {
                new LlmMessage { Role = "system", Content = "You are helpful" },
                new LlmMessage { Role = "user", Content = "same" }
            }.ToListData<LlmMessage>(Ctx),
            Model = (global::app.type.item.text.@this)"gpt-4o"
        };
        await action2.Attach(null, Ctx);
        await action2.Start();

        await Assert.That(_handler.CallCount).IsEqualTo(2);
    }

    [Test]
    public async Task Query_CacheHit_PropertiesPreserved()
    {
        _handler.Handler = _ => Task.FromResult(
            LlmTestHelper.JsonResponse(
                LlmTestHelper.MakeCompletionResponse("preserved", promptTokens: 5, completionTokens: 10)));

        var action = LlmTestHelper.MakeQuery(Ctx, userText: "props test");
        await action.Attach(null, Ctx);
        var result1 = await action.Start();
        await result1.IsSuccess();

        // Cache hit — goes through RestoreFromCache which deserializes cached value + metadata
        var action2 = LlmTestHelper.MakeQuery(Ctx, userText: "props test");
        await action2.Attach(null, Ctx);
        var result2 = await action2.Start();

        // Verify the cached result value matches original
        await result2.IsSuccess();
        await Assert.That((await result2.Value())?.ToString()).IsEqualTo("preserved");
        // Verify metadata was restored from cache
        await Assert.That((await result2.Opened("Cached"))).IsEqualTo(true);
        await Assert.That((await result2.Opened("RawResponse"))?.ToString()).IsEqualTo("preserved");
        await Assert.That((await result2.Opened("Model"))?.ToString()).IsEqualTo("gpt-6-luna");
        await Assert.That((await result2.Opened("PromptTokens"))).IsNotNull();
        await Assert.That((await result2.Opened("CompletionTokens"))).IsNotNull();
        // No additional HTTP call was made
        await Assert.That(_handler.CallCount).IsEqualTo(1);
    }
}
