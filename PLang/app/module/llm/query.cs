using app.Attributes;
using app.goal;
using app.module.llm.code;

namespace app.module.llm;

/// <summary>
/// Sends a query to an LLM provider. Supports tools, streaming, validation,
/// conversation continuity, caching, and structured output (JSON/code block extraction).
/// </summary>
[Action("query")]
[RequiresCapability("llm")]
public partial class query : IContext
{
    /// <summary>Build-time judgement of my own Message, read as authored (Peek). A missing Message
    /// is the action's own required-parameter verdict, not mine.</summary>
    public async System.Threading.Tasks.Task<global::app.error.@this?> Validate()
    {
        var value = Message.Peek();

        // The binding answers presence, the text instance its own emptiness via truthiness.
        if (!Message.HasValue
            || (value is global::app.type.item.text.@this st && !st.IsTruthy()))
            return new global::app.error.ProgramError("Parameter 'Message' is empty. Must be a list of {Role: string, Content: string} objects. Map system= to {\"Role\": \"system\", \"Content\": \"...\"} and user= to {\"Role\": \"user\", \"Content\": \"...\"}", key: "EmptyParameter");

        // a %variable% is unknown at build: its value is judged when the step runs
        if (Message.HasVariable) return null;

        if (value is not global::app.type.item.list.@this
            && value is not Clr { Value: System.Collections.IList }
            && value is not global::app.type.item.text.@this) // text already handled above
            return new global::app.error.ProgramError($"Parameter 'Message' must be a list of {{Role, Content}} objects, got {value!.Type.Name}", key: "WrongParameterType");

        return null;
    }

    /// <summary>Conversation messages (system, user, assistant).</summary>
    [IsNotNull]
    public partial data.@this<global::app.type.item.list.@this<LlmMessage>> Message { get; init; }

    /// <summary>Goals available as tools for the LLM to call — each a <c>goal.call</c> action whose
    /// Parameter rows declare what the model must supply (a row with no value is required).</summary>
    public partial data.@this<global::app.type.item.list.@this>? Tool { get; init; }

    /// <summary>The call run before and after each tool execution, with %name%, %arguments%,
    /// %status% (starting/completed) and, once completed, %result%.</summary>
    [GoalCallback("status")]
    public partial data.@this<global::app.goal.step.action.@this>? OnToolCall { get; init; }

    /// <summary>The call that validates the LLM's response, with %response%. Returning an error
    /// triggers a retry.</summary>
    [GoalCallback("response")]
    public partial data.@this<global::app.goal.step.action.@this>? OnValidateResponse { get; init; }

    /// <summary>The call run for each chunk of a streamed answer, with %chunk%. A code that can't stream refuses the
    /// query (OpenAI's does).</summary>
    [GoalCallback("chunk")]
    public partial data.@this<global::app.goal.step.action.@this>? OnStream { get; init; }

    /// <summary>The messages as they are sent: a step's own messages hold their variables in the row it wrote
    /// (<c>[{Role: user, Content: "Say hello to %name%"}]</c>), so the row is read as the plain list it is, whose leaves
    /// render with the asker as any list's do, and the messages are made from what it rendered — a message's members
    /// are its characters then. A variable that isn't there fails the read, whole.</summary>
    internal async Task<global::app.data.@this> Messages(global::app.actor.context.@this context)
    {
        global::app.data.@this read;
        if (Message.Peek() is global::app.type.item.source { HasVariable: true } row)
        {
            var plain = context.App.type.list[typeof(global::app.type.item.list.@this)].Kinded(null, row.Type.Template);
            read = new global::app.data.@this("message", row.Declared(plain), context: context);
        }
        // one variable for all of them: what it names
        else if (Message.IsVariable) read = await Message.Follow(context);
        else return context.Ok(await Message.Value());

        var value = await read.Value();
        if (!read.Success) return read;
        // messages already made stay as they are; one value is one message, as a list of it
        if (value is global::app.type.item.list.@this<LlmMessage>) return context.Ok(value);
        var elements = value is global::app.type.item.list.@this list ? list.Items(context) : [read];
        // each rendered element asked as a message, its type's own birth: a text is the user's message, a dict its record
        var messages = new List<LlmMessage>();
        foreach (var element in elements)
        {
            var said = await Said(element, context);
            if (!said.Success) return said;
            if (await said.Value<LlmMessage>() is { } message) messages.Add(message);
            else if (!said.Success) return said;
        }
        return context.Ok(new global::app.type.item.list.@this<LlmMessage>(messages,
            context.App.type.list[typeof(global::app.type.item.list.@this<LlmMessage>)]));
    }

    // An element with its content the text the llm reads: a dict's Content, or the element that is the content itself. An
    // llm is shown a value as a person is, so a secret is **** and never stops the step; what is kept of the message is
    // this text.
    private async Task<global::app.data.@this> Said(global::app.data.@this element, global::app.actor.context.@this context)
    {
        var value = await element.Value();
        if (!element.Success) return element;
        if (value is not global::app.type.item.dict.@this record) return value is LlmMessage ? element : await Text(element, context);
        if (record.Entries(context).FirstOrDefault(entry => entry.Name.Equals("Content", StringComparison.OrdinalIgnoreCase)) is not { } content)
            return element;
        var text = await Text(content, context);
        if (!text.Success) return text;
        return ReferenceEquals(text, content) ? element : new global::app.data.@this(element.Name, record.Set(content.Name, await text.Value()), context: context);
    }

    // A value that is no text yet (a dict or list its json, a file its content, a secret ****) as the text it is written
    // as; a text, a number or any other single value as it is.
    private async Task<global::app.data.@this> Text(global::app.data.@this data, global::app.actor.context.@this context)
    {
        var value = await data.Value();
        if (!data.Success || value is null) return data;
        if (value.IsLeaf && await global::app.View.Out.Secret(value, context) == null) return data;
        using var stream = new System.IO.MemoryStream();
        var written = await context.App.type.list["text"].kind.Encode(stream, data, context, global::app.View.Out);
        return written.Success
            ? context.Ok<global::app.type.item.text.@this>(System.Text.Encoding.UTF8.GetString(stream.ToArray())) : written;
    }

    /// <summary>Whether this ask streams: it names a call for each chunk.</summary>
    internal async Task<bool> IsStreamed() => OnStream != null && await OnStream.Value() != null;

    /// <summary>JSON schema string the LLM must conform to. When set, format defaults to "json".</summary>
    /// <summary>
    /// Optional schema describing the expected response shape. Accepts any value the
    /// developer wrote in .goal source — the builder LLM normalizes it into a
    /// structured form (typically a JSON object Dictionary), but free-form strings,
    /// YAML/XML descriptions, etc. are also valid. The provider serializes to text
    /// before sending to the LLM (JSON via System.Text.Json for structured shapes,
    /// pass-through for strings).
    /// </summary>
    public partial data.@this? Schema { get; init; }

    /// <summary>Response format: "json", "python", "md", etc. Non-json formats extract from code blocks.</summary>
    public partial data.@this<global::app.type.item.text.@this>? Format { get; init; }

    /// <summary>Model override (e.g., "gpt-4o"). Falls back to provider settings default.</summary>
    public partial data.@this<global::app.type.item.text.@this>? Model { get; init; }

    /// <summary>How the query stands to the conversation before it — <c>{continue: %answer%}</c> prepends the
    /// messages of the conversation that response answered. Left out, a fresh conversation.</summary>
    public partial data.@this<global::app.module.llm.type.conversation.@this> Conversation { get; init; }

    /// <summary>Sampling temperature, 0.0 the most deterministic. Left out, the model's own default (some models take no
    /// other).</summary>
    public partial data.@this<global::app.type.item.number.@this>? Temperature { get; init; }

    /// <summary>Top-p (nucleus sampling). 0.0 = greedy, 1.0 = full distribution.</summary>
    public partial data.@this<global::app.type.item.number.@this>? TopP { get; init; }

    /// <summary>How far the query may go — <c>{token, tool, retry}</c>: the tokens in its answer, the tool calls it
    /// makes, the retries of an answer that fails validation. Left out, the limit's defaults.</summary>
    public partial data.@this<global::app.module.llm.type.limit.@this> Limit { get; init; }

    /// <summary>Whether an answer kept from before is used, and this one kept — used, unless the step skips it. Never
    /// for a query with tools.</summary>
    [Default(global::app.module.cache.type.cache.use)]
    public partial data.@this<global::app.type.item.choice.@this<global::app.module.cache.type.cache>> Cache { get; init; }

    [Code]
    public partial ILlm Llm { get; }

    // Polymorphic: response shape depends on Schema (raw string, structured
    // object, tool-call object). The provider declares Data<object>; the
    // action forwards cleanly.
    public async Task<data.@this> Start() => await Llm.Query(this);

    /// <summary>
    /// Compile-time hint: Schema set ⇒ "json" (the LLM is asked to fit a
    /// structured response). Format set without Schema ⇒ Format.Value. Neither
    /// ⇒ bare Ok() (defer to runtime / explicit user hint).
    /// </summary>
    public Task<data.@this> Build()
    {
        // A row marked a template holds a variable with no binding at build — the marker says so,
        // never the characters in it.
        var schemaRow = __action?["Schema"];
        var schema = schemaRow?.Value;
        if (schema is not (null or global::app.type.item.@null.@this)
            && schemaRow!.Type?.Template == null
            && !(schema is global::app.type.item.text.@this st && st.Clr<string>() is "" or null))
            return Task.FromResult(Context.Ok("json"));

        var formatRow = __action?["Format"];
        var format = formatRow?.Value?.ToString();
        if (!string.IsNullOrEmpty(format) && formatRow!.Type?.Template == null)
            return Task.FromResult(Context.Ok(format));

        return Task.FromResult(Context.Ok());
    }
}
