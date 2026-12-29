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
public partial class query : IContext, IScope
{
    /// <summary>At the build's walk: the answer is of the type its schema says, its file read; any other answer isn't known.
    /// Answers why the schema can't be used.</summary>
    public async System.Threading.Tasks.Task<global::app.error.@this?> Scope()
    {
        // the format asked without stopping: what a %variable% holds is known only at run
        var format = await Format.Given() is { Success: true } ? await Kind() : null;
        var shape = Schema is { HasVariable: true } ? Context.Ok() : await Shape(format);
        if (!shape.Success) return shape.Error;
        if (shape.Peek() is global::app.type.@this type)
            await Context.Variable.Set("!data", new data.@this("!data", type.Empty(Context), type, context: Context));
        else await Context.Variable.Remove("!data");
        return null;
    }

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
    /// render with the asker as any list's do, and each message is made from what its element rendered
    /// (<see cref="LlmMessage.From"/>). A variable that isn't there fails the read, whole.</summary>
    internal async Task<global::app.data.@this> Messages(global::app.actor.context.@this context)
    {
        var written = Message.Peek() is global::app.type.item.source { IsVariable: false } row
            ? row.Declared(context.App.type.list[typeof(global::app.type.item.list.@this)].Kinded(null, row.Type.Template))
            : Message.Peek();
        // one variable for all of them is what it names
        var read = await new global::app.data.@this("message", written, context: context).Follow(context);

        var value = await read.Value();
        if (!read.Success) return read;
        // one value is one message, as a list of it
        var elements = value is global::app.type.item.list.@this list ? list.Items(context) : [read];
        var messages = new List<LlmMessage>();
        foreach (var element in elements)
        {
            var made = await LlmMessage.From(element, context);
            if (!made.Success) return made;
            if (await made.Value() is LlmMessage message) messages.Add(message);
        }
        return context.Ok(new global::app.type.item.list.@this<LlmMessage>(messages,
            context.App.type.list[typeof(global::app.type.item.list.@this<LlmMessage>)]));
    }

    /// <summary>Whether this ask streams: it names a call for each chunk.</summary>
    internal async Task<bool> IsStreamed() => OnStream != null && await OnStream.Value() != null;

    /// <summary>What the answer is to be: a type that says what is in a value, as a step writes one (a schema's file,
    /// <c>{name: "dict", schema: {score: "number"}}</c>, <c>{name: "list", kind: "review.schema.json"}</c>), and the answer
    /// is made one; or free words, any value, sent to the model as they are and not checked.</summary>
    public partial data.@this? Schema { get; init; }

    /// <summary>What <see cref="Schema"/> says: the type, each file it names read, or the free words as they were given;
    /// nothing when there is none. A file is named by the step itself, never by a variable. A type's answer is json, so one
    /// beside another <paramref name="format"/> (<see cref="Kind"/>) is refused.</summary>
    internal async Task<data.@this> Shape(string? format)
    {
        if (Schema == null) return Context.Ok();
        var isStep = !Schema.HasVariable;
        var written = await Schema.Held();
        if (!Schema.Success) return Schema;
        if (!await written.AsBooleanAsync(Context)) return Context.Ok();
        if (!IsType(written)) return Schema;
        if (format is not (null or "json")) return Refused(format);
        if (written is global::app.type.@this) return Schema;
        var types = Context.App.type.list;
        return await types.schema.Type(isStep ? written.Retype(types["type"]) : written, Context);
    }

    // Whether `written` is a type, one a variable holds, or says one with something in it: a file, as a text or as an
    // object's name, or an object named a list or a dict, with its `kind` or its `schema`. Any other is free words; a word
    // too many in one that is a type is its error.
    private bool IsType(global::app.type.item.@this written)
    {
        if (written is global::app.type.@this) return true;
        var type = written as global::app.type.item.dict.@this;
        if ((type == null ? written : type.Get("name", Context)?.Peek()) is not global::app.type.item.text.@this said) return false;
        var name = said.ToString();
        return global::app.type.schema.@this.IsFile(name)
            || type != null && name.ToLowerInvariant() is "list" or "dict" && (type.Has("kind") || type.Has("schema"));
    }

    /// <summary>The format the step names (json, md), in small letters however the step writes it; null for none.</summary>
    internal async Task<string?> Kind()
        => await Format.Value() is { } format && format.IsTruthy() ? format.ToString().ToLowerInvariant() : null;

    private data.@this Refused(string format) => Context.Error(new global::app.error.ActionError(
        $"the answer to a schema is json, and the step asks for {format}: leave out the format, or say the schema in words", "FormatInvalid", 400));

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

    // The answer is of the type the schema says, json for free words, else text: the provider makes it, and it is
    // answered as it came.
    public async Task<data.@this> Start() => await Llm.Query(this);

    /// <summary>
    /// What the build knows of the answer: the format the step names, json for free words that name none. Nothing for a
    /// schema that is a type: the answer is made that type here, so the step after it makes it nothing. Nothing for what a
    /// variable holds.
    /// </summary>
    public async Task<data.@this> Build()
    {
        var format = Format is { HasVariable: false } ? await Kind() : null;
        if (Schema is { HasVariable: false } && await Schema.Held() is var written && await written.AsBooleanAsync(Context))
        {
            if (IsType(written)) return format is null or "json" ? Context.Ok() : Refused(format);
            if (Format is not { HasVariable: true }) format ??= "json";
        }
        return format == null ? Context.Ok() : Context.Ok(format);
    }
}
