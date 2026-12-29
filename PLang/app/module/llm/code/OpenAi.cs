using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using app.actor.context;
using app.error;
using app.goal;
using app.module.setting;
using app.type.item.path;
using number = global::app.type.item.number.@this;
using text = global::app.type.item.text.@this;
using item = global::app.type.item.@this;

namespace app.module.llm.code;

/// <summary>
/// OpenAI-compatible LLM provider. Owns the full lifecycle:
/// config, message formatting, HTTP calls (via http module), tool loop,
/// caching (via the app's store), streaming, validation, conversation continuity.
/// </summary>
public sealed class OpenAi : ILlm
{
    public string Name { get; init; } = "OpenAi";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    private const string CacheTable = "LlmCache";

    // USD per 1M tokens. Longest matching prefix wins; missing model → null cost.
    // gpt-6-luna: OpenAI pricing page, 2026-12-21 (its prompt-cache writes have no column here). The gpt-5.4 rows: prices
    // as of 2026-05. Bump when OpenAI publishes a change.
    private static readonly (string prefix, decimal input, decimal cached, decimal output)[] Pricing = new[]
    {
        ("gpt-6-luna",   0.10m, 0.01m,   0.50m),
        ("gpt-5.4-nano", 0.20m, 0.02m,   1.25m),
        ("gpt-5.4-mini", 0.75m, 0.075m,  4.50m),
        ("gpt-5.4",      2.50m, 0.25m,  15.00m),
    };

    private static (decimal input, decimal cached, decimal output)? PriceFor(string? model)
    {
        if (string.IsNullOrEmpty(model)) return null;
        (string prefix, decimal input, decimal cached, decimal output)? best = null;
        foreach (var row in Pricing)
            if (model.StartsWith(row.prefix, StringComparison.OrdinalIgnoreCase)
                && (best is null || row.prefix.Length > best.Value.prefix.Length))
                best = row;
        return best is null ? null : (best.Value.input, best.Value.cached, best.Value.output);
    }

    public async Task<data.@this> Query(query action)
    {
        var app = action.Context.App;
        var context = action.Context;
        if (await action.IsStreamed())
            return context.Error(new global::app.error.@this(
                "llm.query can't stream yet: its OnStream would never be called. Leave it out, and the whole answer comes at once",
                "StreamNotSupported", 501));

        // --- Config: the llm module's settings; the endpoint and key are the answer's (Live asks the key when it sends) ---
        var llm = await context.Setting.Get<global::app.module.llm.setting.@this>();
        var (answer, error) = app.Code.Get<IAnswer>();
        if (answer == null) return context.Error(error!);
        var model = action.Model == null ? null : (await action.Model.Value())?.ToString();
        if (string.IsNullOrEmpty(model)) model = llm.Model.ToString();

        // --- Validate ---
        // Message is there: the [IsNotNull] guard refused it before the run if a variable it holds held nothing. An empty
        // list is a ValidationError. The .NET edge: the message list lowers ITSELF to the API's CLR shape.
        var listed = await action.Messages(context);
        if (!listed.Success) return listed;
        var rawMessages = (await listed.Value())?.Clr<List<LlmMessage>>();
        if (rawMessages is not { Count: > 0 })
            return context.Error(new ActionError("Messages list is empty or null", "ValidationError", 400));

        // --- Build messages ---
        // %vars% in the message content (e.g. %goalForLlm%) are resolved when Messages materializes —
        // a template=plang container resolves its string leaves at .Value() (dict/list.Value).
        var messages = CloneMessages(rawMessages);
        var format = await action.Kind();
        var shape = await action.Shape(format);
        if (!shape.Success) return shape;

        // a record that refuses what the step wrote answers why
        if (await action.Conversation.Value() is not { } conversation) return context.Error(action.Conversation.Error!);
        if (await action.Limit.Value() is not { } limit) return context.Error(action.Limit.Error!);
        // the conversation continued rides on the response it continues: its messages, and its schema when this
        // query gives none, nor a format that schema's answer isn't in
        if (conversation.Continue is { } continued)
        {
            // a conversation continues an llm answer — the response carries its messages; a value that carries none
            // continues nothing
            var previous = await continued.Follow(context);
            var held = new global::app.data.@this("Messages", previous.Properties["Messages"], parent: previous);
            if (!held.HasValue || await held.Value() is not global::app.type.item.@this history)
                return context.Error(new global::app.error.@this(
                    $"a conversation continues an llm answer; %{previous.Name}% isn't one", "ConversationInvalid", 400));
            messages.InsertRange(0, history.Clr<List<LlmMessage>>() ?? new List<LlmMessage>());
            var said = new global::app.data.@this("Schema", previous.Properties["Schema"], parent: previous);
            if (shape.Peek().IsNull && said.HasValue && format is null or "json") shape = said;
        }

        // What the answer is made (null for free words, and for no schema), and what the model is told of it. One that was
        // kept is opened here, so what is sent and what is checked are one.
        global::app.type.@this? type = null;
        string? schema = null;
        try
        {
            if (await shape.Value() is global::app.type.@this written)
            {
                type = await app.type.list.schema.Open(written, context);
                schema = await new global::app.type.schema.serializer.Writer(context).Text(type);
            }
            else if (!shape.Peek().IsNull)
            {
                // words are sent bare, and an object of them as json
                using var stream = new System.IO.MemoryStream();
                await app.type.list["text"].kind.Encode(stream, shape, context);
                schema = Encoding.UTF8.GetString(stream.ToArray());
            }
        }
        catch (AppException refused) { return context.Error(refused.Error); }
        if (!shape.Success) return shape;

        // Snapshot originals BEFORE format mutation
        var originalMessages = CloneMessages(messages);

        // Append format/schema instruction: the answer to a schema is json when the step names no format
        var effectiveFormat = format ?? (schema != null ? "json" : null);
        var formatInstruction = BuildFormatInstruction(effectiveFormat, schema);
        if (formatInstruction != null)
        {
            var systemMsg = messages.Find(m => m.Role == "system");
            if (systemMsg != null)
                systemMsg.Content += "\n" + formatInstruction;
            else
                messages.Insert(0, new LlmMessage { Role = "system", Content = formatInstruction });
        }

        // the app's debugger, when the run debugs, shows the request before it goes out
        await (context.App.debug?.Request(messages, schema, context) ?? Task.CompletedTask);

        // --- Cache check ---
        // The cache is the query's to use, unless the app's build skips it: read at this ask, so a build's setting written
        // in any order holds. Gating cacheKey also skips the write below (guarded by cacheKey != null), so skip is a full
        // bypass: no read, no stale entry left behind.
        List<Tool>? goalTools = await ToolsOf(action);
        // the step's temperature; none given, the request sends none and the model uses its own
        var temperature = action.Temperature == null ? null : await action.Temperature.Value();
        // the step's top-p, as its temperature: none given, none sent
        var topP = action.TopP == null ? null : await action.TopP.Value();
        string? cacheKey = null;
        var skipped = context.App.Mode.Value == global::app.Mode.Build
            && (await context.Setting.Get<global::app.module.build.setting.@this>()).Cache.Value == global::app.module.cache.type.cache.skip;
        if (!skipped && (await action.Cache.Value())?.Value == global::app.module.cache.type.cache.use && goalTools == null)
        {
            cacheKey = ComputeCacheKey(messages, model, temperature?.ToDouble(), topP?.ToDouble(), limit.Token, schema, format);
            var cached = await app.store.Get<global::app.type.item.@this>(CacheTable, cacheKey);
            // A missing key returns the null citizen (Ok(null) → Peek is null.this),
            // which is a real instance — test .IsNull, not a C# != null reference check.
            if (cached.Success && cached.Peek() is { IsNull: false } && await RestoreFromCache(cached, type) is { } kept)
            {
                SetProp(kept, "Schema", (object?)type ?? schema);
                return kept;
            }
        }

        // --- Build tools for API ---
        List<object>? apiTools = null;
        if (goalTools is { Count: > 0 })
        {
            apiTools = goalTools.Select(t => (object)new Dictionary<string, object>
            {
                ["type"] = "function",
                ["function"] = new Dictionary<string, object?>
                {
                    ["name"] = t.Name,
                    ["description"] = "",
                    ["parameters"] = BuildParamSchema(t.Declared, context)
                }
            }).ToList();
        }

        // --- Tracking ---
        int toolCallCount = 0;
        int validationRetries = 0;
        string? lastContent = null;
        int totalPromptTokens = 0;
        int totalCompletionTokens = 0;
        int totalCachedTokens = 0;
        decimal? totalCost = null;
        bool unknownModelLogged = false;

        while (true)
        {
            // --- Build request body ---
            var (apiMessages, unread) = await ToApiMessages(messages, app, context);
            if (unread != null) return unread;
            var body = new Dictionary<string, object?>
            {
                ["model"] = model,
                ["messages"] = apiMessages,
                ["temperature"] = temperature?.ToDouble(),
                ["max_completion_tokens"] = limit.Token.ToInt64(),
                ["top_p"] = topP?.ToDouble()
            };
            // Chat Completions takes tool calls only with reasoning_effort none, from GPT-5.4 on (OpenAI's migration guide)
            if (apiTools != null)
            {
                body["tools"] = apiTools;
                body["reasoning_effort"] = "none";
            }

            // Remove null entries
            body = body.Where(kv => kv.Value != null).ToDictionary(kv => kv.Key, kv => kv.Value);

            // --- The request answered: by OpenAI, or a test's saved answers ---
            data.@this httpResult = await answer.Ask(new data.@this("", body, context: context), action);
            if (!httpResult.Success)
                return httpResult;

            // --- Parse response: the body materializes as a clr(json) and is NAVIGATED by path
            // through its own kind (never lowered to a dict). OpenAi's loop is async, so each hop
            // is the async Get door; no Value<dict>, no reflection.
            var response = httpResult;

            // Usage / cost, summed over the loop's requests.
            if (await Nav<item>(response, "usage") != null)
            {
                number callPrompt     = await Nav<number>(response, "usage.prompt_tokens") ?? 0;
                number callCompletion = await Nav<number>(response, "usage.completion_tokens") ?? 0;
                number callCached     = await Nav<number>(response, "usage.prompt_tokens_details.cached_tokens") ?? 0;

                totalPromptTokens     += callPrompt.ToInt32();
                totalCompletionTokens += callCompletion.ToInt32();
                totalCachedTokens     += callCached.ToInt32();

                // Cost: prompt_tokens includes the cached portion, so bill cached
                // separately and subtract it from the non-cached input bucket.
                var price = PriceFor(model);
                if (price is { } p)
                {
                    int nonCachedInput = Math.Max(0, callPrompt.ToInt32() - callCached.ToInt32());
                    totalCost = (totalCost ?? 0m)
                        + (decimal)nonCachedInput            * p.input  / 1_000_000m
                        + (decimal)callCached.ToInt32()      * p.cached / 1_000_000m
                        + (decimal)callCompletion.ToInt32()  * p.output / 1_000_000m;
                }
                else if (!unknownModelLogged)
                {
                    unknownModelLogged = true;
                    await (context.App.debug?.Write($"llm.query: no pricing entry for model {model}, cost not computed", context) ?? Task.CompletedTask);
                }
            }

            // First choice
            if (await Nav<item>(response, "choices[0]") == null)
                return context.Error(new ActionError("No choices in LLM response", "EmptyResponse", 500));

            string? content = (await Nav<text>(response, "choices[0].message.content"))?.ToString();

            // Check finish_reason BEFORE parsing content — a truncated response
            // is not a JSON bug, it's the model running out of output budget. The
            // same goes for content_filter (model refused) and other non-"stop"
            // terminations. Surface these as dedicated errors so callers don't
            // waste time parsing incomplete JSON.
            var finishReason = (await Nav<text>(response, "choices[0].finish_reason"))?.ToString();
            var isTerminal = finishReason != null
                && finishReason != "stop"
                && finishReason != "tool_calls";
            if (isTerminal)
            {
                var key = finishReason switch
                {
                    "length" => "ResponseTruncated",
                    "content_filter" => "ResponseFiltered",
                    _ => "ResponseIncomplete"
                };
                var msg = finishReason == "length"
                    ? $"LLM output hit the max-tokens limit before finishing ({totalCompletionTokens} completion tokens). Raise limit.token or shorten the prompt."
                    : finishReason == "content_filter"
                    ? "LLM refused the request via content filter."
                    : $"LLM response ended abnormally (finish_reason={finishReason}).";
                return context.Error(new ActionError(msg, key, 400)
                {
                    Detail = (global::app.type.item.dict.@this)item.Create(new Dictionary<string, object?>
                    {
                        ["FinishReason"] = finishReason,
                        ["RawResponse"] = content == null ? null : await Raw(content, null, type, context),
                        ["Model"] = model,
                        ["PromptTokens"] = totalPromptTokens,
                        ["CompletionTokens"] = totalCompletionTokens,
                        ["Limit"] = limit
                    }, context)
                });
            }

            // --- Tool calls? ---  navigate them off the clr(json) response (no dict lowering).
            var toolCalls = await ParseToolCalls(response);
            if (toolCalls.Count > 0)
            {
                if (toolCallCount >= limit.Tool.ToInt64())
                    break; // hit limit

                lastContent = content;

                // Slice to remaining budget — never execute more tools than the limit allows
                int remaining = limit.Tool.ToInt32() - toolCallCount;
                if (toolCalls.Count > remaining)
                    toolCalls = toolCalls.Take(remaining).ToList();

                // Append assistant message with tool_calls to conversation
                messages.Add(new LlmMessage
                {
                    Role = "assistant",
                    Content = content,
                    ToolCalls = toolCalls
                });

                // The tools are called in order, each as its goal.call says: a plain one runs to its end before
                // the next is called; a Parallel one answers a task at once and runs on. Each result is made when
                // its call has ended, and they go back in call order.
                // a Parallel tool's call answers its task: the result is made once the task has ended
                async Task<string> Ended(type.tool.call.@this tc, data.@this called)
                    => await Result(action, tc, await called.Use<global::app.task.@this>(task => task.Wait()));

                var ending = new List<Task<string>>();
                var running = new List<Task<string>>();
                foreach (var tc in toolCalls)
                {
                    var tool = goalTools?.Find(t => t.Name == tc.Name);
                    var side = tool?.Call.Parallel is { } asked && await asked.ToBooleanAsync() ? await asked.Value() : null;
                    // a Parallel tool waits for a place first: at most its cpu run at once
                    if (side != null)
                        while (running.Count(r => !r.IsCompleted) >= side.At)
                            await Task.WhenAny(running.Where(r => !r.IsCompleted));
                    var called = await Call(action, tc, goalTools);
                    var end = called.Success && side != null ? Ended(tc, called) : Task.FromResult(await Result(action, tc, called));
                    if (called.Success && side != null) running.Add(end);
                    ending.Add(end);
                }
                var results = new List<string>();
                foreach (var end in ending) results.Add(await end);

                // Append tool results
                for (int i = 0; i < toolCalls.Count; i++)
                {
                    messages.Add(new LlmMessage
                    {
                        Role = "tool",
                        ToolCallId = toolCalls[i].Id,
                        Content = results[i]
                    });
                    toolCallCount++;
                }

                continue; // re-query with tool results
            }

            // --- No tool calls — content response ---
            var result = await Answer(content ?? "", effectiveFormat, type, context);
            // by everything that keeps the answer's characters or shows them
            var raw = await Raw(content ?? "", result, type, context);
            await (context.App.debug?.Response(raw.ToString(), context) ?? Task.CompletedTask);

            // --- The schema --- an answer that doesn't fit is asked for again, told what is wrong and nothing of what it
            // held; any other error (an event that refuses it) is the query's.
            if (result.Error is ValidationError unfit && type != null && validationRetries < limit.Retry.ToInt64())
            {
                await Retry(unfit.Message);
                continue;
            }
            if (!result.Success && type != null) return result;

            // --- JSON validation --- a json answer is used now: its value is read, parsing once; one that isn't json is
            // the query's error.
            if (effectiveFormat == "json" && type == null)
            {
                await result.Value();
                if (!result.Success)
                    return context.Error(new ActionError(
                        "Response is not valid JSON", "JsonParseError", 400)
                    {
                        Detail = (global::app.type.item.dict.@this)item.Create(new Dictionary<string, object?>
                        {
                            ["RawResponse"] = raw,
                            ["Model"] = model,
                            ["Schema"] = schema
                        }, context)
                    });
            }

            // --- Custom validation ---
            if ((action.OnValidateResponse == null ? null : await action.OnValidateResponse.Value()) is { } validator)
            {
                // The answer is the validator's %response% and its first %!data%, in a frame for it — never the caller's own
                // variables: the value the schema made of it, else its text.
                data.@this validationResult;
                object? value = type != null ? result.Peek() : ExtractResponse(content ?? "", effectiveFormat);
                await using (context.call.Push([new data.@this("response", value, context: context), new data.@this("!data", value, context: context)],
                                 await context.call.Setting(), validator))
                    validationResult = await validator.Start(context);

                if (!validationResult.Success)
                {
                    var validationError = validationResult.Error?.Message ?? "Unknown validation error";

                    if (validationRetries >= limit.Retry.ToInt64())
                    {
                        await Debug($"no retries left: {validationError}");
                        return context.Error(new ActionError(
                            $"LLM validation failed: {validationError}",
                            "ValidationFailed", 400));
                    }

                    await Retry(validationError);
                    continue; // re-query
                }
            }

            // --- The conversation as sent (pre-mutation originals) and the answer: what a later query continues ---
            originalMessages.Add(new LlmMessage { Role = "assistant", Content = raw.ToString() });
            var conversed = global::app.type.item.@this.Create(originalMessages, context);

            // --- Cache store ---
            // Properties are [JsonIgnore] on Data, so store metadata as the value itself
            if (cacheKey != null)
            {
                var cacheEntry = new Dictionary<string, object?>
                {
                    // the answer is made again of this, as a fresh one is; what it is to be, the query says
                    ["RawResponse"] = raw,
                    ["Model"] = model,
                    ["PromptTokens"] = totalPromptTokens,
                    ["CompletionTokens"] = totalCompletionTokens,
                    ["TotalTokens"] = totalPromptTokens + totalCompletionTokens,
                    ["CachedTokens"] = totalCachedTokens,
                    ["Cost"] = totalCost,
                    ["ToolCallCount"] = toolCallCount,
                    ["ValidationRetries"] = validationRetries,
                    ["Format"] = effectiveFormat,
                    ["Messages"] = conversed
                };
                await app.store.Set(CacheTable, cacheKey, new data.@this("cache", cacheEntry, context: context));
            }

            // --- Populate response properties ---
            SetProp(result, "RawResponse", raw);
            SetProp(result, "Model", model);
            SetProp(result, "Messages", conversed);
            SetProp(result, "Temperature", temperature);
            SetProp(result, "Limit", limit);
            SetProp(result, "Cached", false);
            SetProp(result, "PromptTokens", totalPromptTokens);
            SetProp(result, "CompletionTokens", totalCompletionTokens);
            SetProp(result, "TotalTokens", totalPromptTokens + totalCompletionTokens);
            SetProp(result, "CachedTokens", totalCachedTokens);
            SetProp(result, "Cost", totalCost);
            SetProp(result, "ToolCallCount", toolCallCount);
            SetProp(result, "ValidationRetries", validationRetries);
            SetProp(result, "Format", effectiveFormat);
            SetProp(result, "Schema", (object?)type ?? schema);

            return result;
        }

        // The next question tells the model why its answer was refused; the program's output is told nothing of it.
        async Task Retry(string why)
        {
            validationRetries++;
            await Debug($"retry {validationRetries}/{limit.Retry}: {why}");
            messages.Add(new LlmMessage { Role = "user", Content = $"Your response failed validation: {why}\nPlease fix and try again." });
        }

        Task Debug(string text) => context.App.debug?.Write($"llm.query: the answer was refused, {text}", context) ?? Task.CompletedTask;

        // Loop exited via break (limit.tool): the model has given no answer, so nothing was made what the schema says
        if (type != null)
            return context.Error(new ActionError(
                $"the model called tools {toolCallCount} times, all it may, and gave no {type}. Raise limit.tool", "ResponseIncomplete", 400));
        var exitResult = context.Ok(lastContent);
        SetProp(exitResult, "Model", model);
        SetProp(exitResult, "ToolCallCount", toolCallCount);
        SetProp(exitResult, "PromptTokens", totalPromptTokens);
        SetProp(exitResult, "CompletionTokens", totalCompletionTokens);
        SetProp(exitResult, "TotalTokens", totalPromptTokens + totalCompletionTokens);
        SetProp(exitResult, "CachedTokens", totalCachedTokens);
        SetProp(exitResult, "Cost", totalCost);
        SetProp(exitResult, "Truncated", true);
        return exitResult;
    }

    // --- Tool execution ---

    // The tool call made: OnToolCall "starting", then the held goal.call with the model's arguments — its answer (a
    // Parallel call's is its task), or why it couldn't be made (an unknown tool, arguments that don't read).
    private static async Task<data.@this> Call(query action, type.tool.call.@this toolCall, List<Tool>? tools)
    {
        var context = action.Context;
        // one ask for the tool call: its OnToolCall frame and the tool's own are pushed through this door
        var setting = await context.call.Setting();

        // OnToolCall — starting. The run-state binds in a frame for the held call (never the caller's own
        // variables: a user's %name% stays theirs); the held call runs as itself.
        if (action.OnToolCall != null && await action.OnToolCall.Value() is { } onToolCall)
            await using (context.call.Push(toolCall.State(type.tool.call.status.starting, null, context), setting, onToolCall))
                await onToolCall.Start(context);

        if (tools?.Find(t => t.Name == toolCall.Name) is not { } tool)
            return context.Error(new ServiceError($"unknown tool '{toolCall.Name}'", "UnknownTool", 404));

        // The model's arguments are what this invocation supplies: the held call runs inside a
        // frame born with them, FOR it — its valued rows are defaults that yield to a supplied name,
        // and a parallel sibling sees its own frame (a task keeps the frame it was started in). A dict of those the model
        // gave is its first %!data%.
        var parameters = tool.Arguments(toolCall.Arguments, context);
        if (parameters.Find(p => !p.Success) is { } unread) return unread;
        var arguments = parameters.Where(p => p.IsInitialized)
            .Aggregate(new global::app.type.item.dict.@this(context.App.type.list[typeof(global::app.type.item.dict.@this)]), (dict, argument) => dict.Set(argument));
        await using (context.call.Isolate([.. parameters, context.Ok(arguments).Copy("!data")], setting, tool.Held))
            return await tool.Held.Start(context);
    }

    // What goes back to the model for an ended tool call: its result as json ("" for none), or "Error: " and why;
    // then OnToolCall "completed".
    private static async Task<string> Result(query action, type.tool.call.@this toolCall, data.@this ended)
    {
        var context = action.Context;
        string result;
        if (!ended.Success)
            result = "Error: " + (ended.Error?.Message ?? "Unknown error");
        else if (ended.Peek().IsNull)
            result = "";
        else
        {
            // The tool result writes ITSELF as text — a message's content: a leaf bare, a structure as compact json
            // (tokens cost) — never STJ on the item (property bag).
            using var ms = new System.IO.MemoryStream();
            await context.App.type.list["text"].kind.Encode(ms, ended, context);
            result = System.Text.Encoding.UTF8.GetString(ms.ToArray());
        }

        // OnToolCall — completed
        if (action.OnToolCall != null && await action.OnToolCall.Value() is { } onToolCall)
            await using (context.call.Push(toolCall.State(type.tool.call.status.completed, ended, context), await context.call.Setting(), onToolCall))
                await onToolCall.Start(context);

        return result;
    }

    // --- Message formatting ---

    // The messages as the api takes them; or, when an image can't be read, or its permission is a question that waits, that
    // answer to hand back whole: nothing is sent.
    private static async Task<(List<object>? Messages, data.@this? Unread)> ToApiMessages(List<LlmMessage> messages, global::app.@this app, actor.context.@this context)
    {
        var result = new List<object>();
        foreach (var msg in messages)
        {
            if (msg.Role == "tool")
            {
                result.Add(new Dictionary<string, object?>
                {
                    ["role"] = "tool",
                    ["content"] = msg.Content ?? "",
                    ["tool_call_id"] = msg.ToolCallId
                });
                continue;
            }

            if (msg.ToolCalls != null && msg.ToolCalls.Count > 0)
            {
                // Assistant message with tool calls
                var apiMsg = new Dictionary<string, object?>
                {
                    ["role"] = "assistant",
                    ["content"] = msg.Content,
                    ["tool_calls"] = msg.ToolCalls.Select(tc => new Dictionary<string, object>
                    {
                        ["id"] = tc.Id,
                        ["type"] = "function",
                        ["function"] = new Dictionary<string, string>
                        {
                            ["name"] = tc.Name,
                            ["arguments"] = tc.Arguments
                        }
                    }).ToList()
                };
                result.Add(apiMsg);
                continue;
            }

            // Regular message — may have images
            if (msg.Images != null && msg.Images.Count > 0)
            {
                var contentParts = new List<object>();
                if (!string.IsNullOrEmpty(msg.Content))
                    contentParts.Add(new Dictionary<string, string> { ["type"] = "text", ["text"] = msg.Content });

                foreach (var image in msg.Images)
                {
                    var (imageContent, unread) = await ResolveImage(image, app, context);
                    if (imageContent == null) return (null, unread);
                    contentParts.Add(imageContent);
                }

                result.Add(new Dictionary<string, object>
                {
                    ["role"] = msg.Role,
                    ["content"] = contentParts
                });
            }
            else
            {
                result.Add(new Dictionary<string, object?>
                {
                    ["role"] = msg.Role,
                    ["content"] = msg.Content
                });
            }
        }
        return (result, null);
    }

    // One image as the api takes it; or the read's answer to hand back whole when there is none.
    private static async Task<(object? Image, data.@this? Unread)> ResolveImage(string image, global::app.@this app, actor.context.@this context)
    {
        if (image.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || image.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return (new Dictionary<string, object>
            {
                ["type"] = "image_url",
                ["image_url"] = new Dictionary<string, string> { ["url"] = image }
            }, null);
        }

        // Try file path — its reference's raw content, gated: in-root fast-passes, out-of-root
        // surfaces as a permission prompt or denial.
        // The probe is whether the image names a file: a string that can't be a path at all (a base64 payload
        // too long or with characters no path takes) is no file, and neither is a path to nothing (404). Any
        // other failure (a denied read, an IO error), and a question that waits, is the query's, not a guess at base64.
        global::app.type.item.path.@this? imgPath = null;
        try { imgPath = global::app.type.item.path.@this.Resolve(image, context); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException) { }
        if (imgPath != null)
        {
            var content = await imgPath.Bytes(context);
            if (content.Exits) return (null, content);
            // OpenAI takes an attached image as a data URI — composed here, at its boundary.
            if (content.Success && content.Peek() is global::app.type.item.binary.@this { Value.Length: > 0 } bytes)
            {
                var mime = imgPath.Mime(context).ToString();
                return (new Dictionary<string, object>
                {
                    ["type"] = "image_url",
                    ["image_url"] = new Dictionary<string, string>
                    {
                        ["url"] = $"data:{mime};base64,{Convert.ToBase64String(bytes.Value)}"
                    }
                }, null);
            }
            if (!content.Success && content.Error is { } unread && !unread.Status.Equals((global::app.type.item.status.@this)404))
                return (null, content);
        }

        // Assume base64
        return (new Dictionary<string, object>
        {
            ["type"] = "image_url",
            ["image_url"] = new Dictionary<string, string>
            {
                ["url"] = image.StartsWith("data:") ? image : $"data:image/png;base64,{image}"
            }
        }, null);
    }

    // --- Format handling ---

    private static string? BuildFormatInstruction(string? format, string? schema)
    {
        if (format == null) return null;
        return (format == "json" ? "You MUST respond in JSON" : $"You MUST respond in ```{format}``` code block")
            + (schema != null ? $", schema: {schema}" : "");
    }

    // The part of the model's answer its format asks for: the answer as it is when no format was asked; the
    // content of a code block fenced as the format (or any code block) — a json answer fenced as ```json too.
    private static string ExtractResponse(string content, string? format)
    {
        if (format == null)
            return content;

        // Try format-specific code block
        var pattern = $"```{Regex.Escape(format)}\\n(.*?)\\n```";
        var match = Regex.Match(content, pattern, RegexOptions.Singleline);
        if (match.Success)
            return match.Groups[1].Value;

        // Fallback: any code block
        match = Regex.Match(content, "```\\n?(.*?)\\n?```", RegexOptions.Singleline);
        if (match.Success)
            return match.Groups[1].Value;

        return content;
    }

    /// <summary>
    /// The model's answer as a value: the part its <paramref name="format"/> asks for, decoded by that
    /// format's kind (json → json, md → text/md; no format, or one no type reads, is text) — content from
    /// outside, so a birth through its type, left unread until touched. The live answer and the cache replay
    /// both read it here, so a replayed answer is the same value as a fresh one (the cache keeps the plain
    /// response text, never a parsed object). With a <paramref name="type"/> it is read and made one, and an answer that
    /// doesn't fit is the <see cref="ValidationError"/>; one that is no json is a text, which doesn't fit either.
    /// </summary>
    private async Task<data.@this> Answer(string rawResponse, string? format, global::app.type.@this? type, actor.context.@this context)
    {
        var types = context.App.type.list;
        var said = ExtractResponse(rawResponse, format);
        // the response's format by its MIME or extension (never an app-wide search by bare name)
        var kind = format != null && types.Format(format) is { Owner: not null } read ? read : types.Mime("text/plain");
        var answer = await kind.Decode(Encoding.UTF8.GetBytes(said), context);
        if (type == null) return answer;
        var value = await answer.Value();
        if (!answer.Success) value = new text(said, types["text"]);
        // a list of a plain type isn't looked into at its birth (`as list of number`), and what a model answers is
        if (!type.IsShaped)
        {
            var made = await new global::app.type.schema.make.@this(context).Create(type, new data.@this("", value, context: context));
            if (!made.Success) return made;
            value = made.Peek();
        }
        return await type.Create(value, context);
    }

    // The characters `said` of an answer that is to be a `type`, as they are kept and shown. When a secret may be in them they
    // are one: kept whole, and shown as the value `answer` that was made of them, its secrets masked; masked whole when none
    // was. The characters themselves are never searched for it: a key written twice or a letter written as \u would leave it in.
    private async Task<item> Raw(string said, data.@this? answer, global::app.type.@this? type, actor.context.@this context)
    {
        var types = context.App.type.list;
        if (type == null || !types.schema.IsSecret(type)) return new text(said, types["text"]);
        if (answer?.Success != true) return new global::app.type.item.sensitive.@this(said, types["sensitive"]);
        using var stream = new MemoryStream();
        var written = await types["text"].kind.Encode(stream, answer, context, global::app.View.Out);
        return written.Success
            ? new global::app.type.item.sensitive.@this(said, Encoding.UTF8.GetString(stream.ToArray()), types["sensitive"])
            : new global::app.type.item.sensitive.@this(said, types["sensitive"]);
    }

    // --- Parameter schema ---

    private static Dictionary<string, object> BuildParamSchema(IReadOnlyList<data.@this> parameters, actor.context.@this context)
    {
        var writer = new global::app.type.schema.serializer.Writer(context);
        if (parameters.Count == 0)
            return new Dictionary<string, object>
            {
                ["type"] = "object",
                ["properties"] = new Dictionary<string, object>()
            };

        var props = new Dictionary<string, object>();
        var required = new List<string>();

        foreach (var param in parameters)
        {
            // one of any type, or of a type that json schema can't say (a path, a choice), is told as a text; one that says
            // what is in it, as an object or an array, since no file goes with a tool
            props[param.Name] = context.App.type.list[param.Type.Unshaped, context] is { Polymorphic: false } type && writer.Write(type) is { } said
                ? said : new Dictionary<string, object?> { ["type"] = "string" };
            if (param.Peek().IsNull)
                required.Add(param.Name);
        }

        var result = new Dictionary<string, object>
        {
            ["type"] = "object",
            ["properties"] = props
        };
        if (required.Count > 0)
            result["required"] = required;

        return result;
    }

    // --- Caching ---

    private static string ComputeCacheKey(List<LlmMessage> messages, string model,
        double? temperature, double? topP, global::app.type.item.number.@this token, string? schema, string? format)
    {
        var sb = new StringBuilder();
        foreach (var msg in messages)
        {
            sb.Append(msg.Role).Append(':').Append(msg.Content ?? "").Append('|');
            if (msg.Images != null)
                foreach (var img in msg.Images)
                    sb.Append("img:").Append(img).Append('|');
        }
        sb.Append("model:").Append(model);
        sb.Append("temp:").Append(temperature);
        sb.Append("top:").Append(topP).Append("token:").Append(token);
        if (schema != null) sb.Append("schema:").Append(schema);
        if (format != null) sb.Append("format:").Append(format);

        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString()));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    // --- Response parsing ---

    // Tool calls are just part of the response — navigate them off the clr(json) through its own
    // kind (enumerate the array, navigate each element), never lowering json to a dict/list.
    private static async System.Threading.Tasks.ValueTask<List<type.tool.call.@this>> ParseToolCalls(data.@this response)
    {
        var result = new List<type.tool.call.@this>();
        var arr = await response.Get("choices[0].message.tool_calls");
        if (!arr.IsInitialized) return result;

        foreach (var (_, el) in await arr.EnumerateItems())
            result.Add(new type.tool.call.@this
            {
                Id        = (await Nav<text>(el, "id"))?.ToString() ?? "",
                Name      = (await Nav<text>(el, "function.name"))?.ToString() ?? "",
                Arguments = (await Nav<text>(el, "function.arguments"))?.ToString() ?? ""
            });
        return result;
    }

    // Navigate a value by path (async, through its own kind) and hand it typed — null on a miss.
    // Keeps a json response as clr: no Value<dict> lowering, just the value's own kind navigation.
    private static async System.Threading.Tasks.ValueTask<T?> Nav<T>(data.@this value, string path)
        where T : global::app.type.item.@this
    {
        var d = await value.Get(path);
        if (!d.IsInitialized) return null;
        return (await d.Value()) as T;
    }

    // --- Helpers ---

    /// <summary>
    /// The answer an earlier query kept in the app's store, made again of its characters as a fresh one is; null when they
    /// can't be read, or what they say is no <paramref name="type"/>, and the model is asked.
    /// The cache stores metadata as a dictionary since Data.Properties is [JsonIgnore].
    /// </summary>
    private async Task<data.@this?> RestoreFromCache(data.@this cached, global::app.type.@this? type)
    {
        // a stored dict is still its characters until it is read
        var cachedValue = await cached.Value();
        var props = new Dictionary<string, object?>();

        // The cache entry round-trips as a native dict (in-memory) or a clr(json) (through the
        // json reader) — both enumerate uniformly: a clr(json) round-trips as raw json, so no
        // per-shape reconstruction is needed.
        System.Collections.Generic.IEnumerable<data.@this>? entries = cachedValue switch
        {
            global::app.type.item.dict.@this d => d.Entries(cached.Context),
            global::app.type.clr.@this c => c.Enumerate(cached.Context),
            _ => null
        };
        // each property read through its Data, so a stored one comes back as what it is, not its wire
        foreach (var entry in entries ?? []) props[entry.Name] = await entry.Value();

        // An LLM's answer is data from outside, never a template: the store hands its values back
        // unopened (a %name% in them reads as a template's variable there), so the raw response is
        // taken as the text it is — its raw content, never opened through a door that renders it.
        static string? AsText(object? v) => v switch
        {
            string s => s,
            global::app.type.item.wire.@this => null,   // still encoded
            global::app.type.item.source { RawText: { } raw } => raw,
            global::app.type.item.text.@this t => t.Clr<string>(),
            global::app.type.item.sensitive.@this secret => secret.Characters,
            _ => null,
        };
        if (AsText(props.GetValueOrDefault("RawResponse")) is not { } said) return null;
        var result = await Answer(said, AsText(props.GetValueOrDefault("Format")), type, cached.Context);
        if (!result.Success) return null;
        SetProp(result, "Cached", true);
        foreach (var kvp in props)
            SetProp(result, kvp.Key, kvp.Value);
        SetProp(result, "RawResponse", await Raw(said, result, type, cached.Context));
        return result;
    }

    private static void SetProp(data.@this data, string name, object? value)
    {
        data.Properties[name] = value;
    }

    // A tool as the loop needs it: the held goal.call (run as itself) and its bound handler, whose own
    // typed properties answer the goal, the declared parameters and whether it may run in parallel.
    // The function name the model sees is the goal's leaf name — a model function name cannot carry
    // the '/' of an app-absolute address.
    private sealed record Tool(global::app.goal.step.action.@this Held, global::app.module.goal.Call Call, string Name)
    {
        public IReadOnlyList<data.@this> Declared
            => (Call.Parameter?.Peek() as global::app.type.item.list.@this)?.Items(Call.Context).ToList()
               ?? (IReadOnlyList<data.@this>)System.Array.Empty<data.@this>();

        /// <summary>
        /// The model's JSON arguments as this tool takes them — only the names it declares. A name the tool
        /// doesn't declare is never bound (the frame is read before the caller's memory, so an undeclared
        /// name would shadow the caller's own variable): it answers the model as an error, like invalid JSON.
        /// Where the model was silent, a declared row with a value is a default the held call binds itself, and one
        /// with none is supplied as a name that has no value.
        /// The arguments are json, opened by the json kind: each member is born the plang value it is (text, a
        /// number, a bool, null, or a json value navigated by its keys); json that doesn't read, or a value that
        /// isn't an object of named members, answers the model as an error.
        /// </summary>
        public List<data.@this> Arguments(string json, actor.context.@this context)
        {
            var declared = Declared;
            var arguments = new List<data.@this>();
            if (string.IsNullOrEmpty(json)) return Supplied();
            var opened = context.App.type.list["item"].kind["json"]!.Open(json, context)!;
            if (!opened.Success) return [opened];
            if (opened.Peek() is not { IsSequence: false, IsLeaf: false } members)
                return [context.Error(new ServiceError($"the arguments of {Name} are not an object of named arguments", "ArgumentsNotAnObject", 400))];

            var names = declared.Select(d => d.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var (_, argument) in members.EnumerateItems(context))
            {
                if (!names.Contains(argument.Name))
                    return [context.Error(new ServiceError(
                        $"'{argument.Name}' is not an argument of {Name}" + (names.Count == 0 ? " — it takes none" : $" — it takes {string.Join(", ", names)}"),
                        "UnknownArgument", 400))];
                arguments.Add(argument);
            }
            return Supplied();

            // the model's arguments, then each name declared with no value it left out: a field that wasn't sent, of its type
            List<data.@this> Supplied() =>
            [
                .. arguments,
                .. declared.Where(d => d.Peek().IsNull && !arguments.Exists(a => string.Equals(a.Name, d.Name, StringComparison.OrdinalIgnoreCase)))
                    .Select(d => data.@this.NotFound(d.Name, d.Type, context)),
            ];
        }
    }

    // The tools ride as a plang list of held goal.call actions. Null when no tools were passed.
    private static async Task<List<Tool>?> ToolsOf(query action)
    {
        if (action.Tool == null || !await action.Tool.ToBooleanAsync()) return null;
        if (await action.Tool.Value() is not global::app.type.item.list.@this list) return null;
        var tools = new List<Tool>();
        foreach (var row in list.Items(action.Context))
        {
            if (row.Peek() is not global::app.goal.step.action.@this tool) continue;
            if ((await tool.Bind(action.Context)).Handler is not global::app.module.goal.Call call) continue;
            // a tool goes by its goal's name as written, the leaf of an address
            var goal = tool["Name"]?.Value?.RawText ?? "";
            tools.Add(new Tool(tool, call, goal[(goal.LastIndexOf('/') + 1)..]));
        }
        return tools;
    }

    private static List<LlmMessage> CloneMessages(List<LlmMessage> messages)
    {
        return messages.Select(m => new LlmMessage
        {
            Role = m.Role,
            Content = m.Content,
            Images = m.Images != null ? new List<string>(m.Images) : null,
            ToolCallId = m.ToolCallId,
            ToolCalls = m.ToolCalls?.Select(tc => new type.tool.call.@this
            {
                Id = tc.Id,
                Name = tc.Name,
                Arguments = tc.Arguments
            }).ToList()
        }).ToList();
    }

}
