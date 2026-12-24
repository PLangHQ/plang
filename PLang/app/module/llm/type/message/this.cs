using app;
using app.Attributes;

namespace app.module.llm.type.message;

/// <summary>
/// PLang <c>message</c> value — one message in an LLM conversation: Role + Content + optional Images for multimodal.
/// ToolCallId and ToolCalls are internal — used by the provider during tool conversations, never set by the builder.
/// The llm module's own.
/// </summary>
[PlangType("message")]
public class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    [Store, LlmBuilder]
    public string Role { get; set; } = "";

    [Store, LlmBuilder]
    public string? Content { get; set; }

    [Store, LlmBuilder]
    public List<string>? Images { get; set; }

    // --- Tool conversation fields (internal, not exposed to builder) ---

    /// <summary>For role=tool: which call this responds to. Stored, so a conversation saved mid-tool-call keeps it.</summary>
    [Store]
    public string? ToolCallId { get; set; }

    /// <summary>For role=assistant: tools the LLM wants to call. Stored, so a conversation saved mid-tool-call keeps
    /// them.</summary>
    [Store]
    public List<tool.call.@this>? ToolCalls { get; set; }

    /// <summary>A message holds what a step quoted by its content's own characters, never only by the escaped form a
    /// writer gives it.</summary>
    internal override async System.Threading.Tasks.ValueTask<bool> Holds(string quoted, global::app.actor.context.@this context)
        => Content?.Contains(quoted) == true || await base.Holds(quoted, context);

    /// <summary>The message <paramref name="data"/> is: one already made as it is, a dict the record it holds, its
    /// <c>Content</c> the text the llm reads, and any other value the user's message with that text. An llm is shown a
    /// value as a person is, so a secret is <c>****</c> and never stops the step; what is kept of the message is this
    /// text. Bytes have none to read: an image or a binary as content is an error.</summary>
    internal static async System.Threading.Tasks.Task<global::app.data.@this> From(global::app.data.@this data,
        global::app.actor.context.@this context)
    {
        var value = await data.Value();
        if (!data.Success) return data;
        if (value is @this { _content: { } given } made)
        {
            var said = await Text(given, context);
            return !said.Success ? said : context.Ok(new @this
            {
                Role = made.Role, Content = (await said.Value())!.Clr<string>(), Images = made.Images,
                ToolCallId = made.ToolCallId, ToolCalls = made.ToolCalls,
            });
        }
        if (value is @this) return data;
        if (value is not global::app.type.item.dict.@this record) return await Made(await Text(data, context), context);
        var content = record.Entries(context).FirstOrDefault(entry => entry.Name.Equals(nameof(Content), System.StringComparison.OrdinalIgnoreCase));
        if (content == null) return await Made(data, context);
        var text = await Text(content, context);
        return text.Success
            ? await Made(new global::app.data.@this(data.Name, record.Set(content.Name, await text.Value()), context: context), context) : text;
    }

    // A content that is no text yet, as it was given: only writing it makes the text (From), and a birth can't wait for one.
    private global::app.data.@this? _content;

    /// <summary>A message is made from a dict as the record it holds; a content that is a dict or a list is held as it is
    /// given until the message is asked for its text.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        if (Create(raw) is { } made) return made;
        if (raw is not global::app.type.item.dict.@this record)
        {
            data.Fail(new global::app.error.@this(
                $"%{data.Name}% holds a {(raw as global::app.type.item.@this)?.Type.Name ?? raw?.GetType().Name}, and a message is made from a text or a dict of its members",
                "CreateItemDeclined", 400));
            return null;
        }
        var content = record.Entries(data.Context).FirstOrDefault(entry => entry.Name.Equals(nameof(Content), System.StringComparison.OrdinalIgnoreCase));
        if (content?.Peek() is not { IsLeaf: false } value || value is global::app.type.item.source { RawText: not null } and not global::app.type.item.wire.@this)
            return record.Clr(typeof(@this), data.Context) as @this;
        var message = (@this)record.Set(content.Name, "").Clr(typeof(@this), data.Context)!;
        message.Content = null;
        message._content = content;
        return message;
    }

    /// <summary>A message is written by its members; one whose content is no text yet has none to write, and says so.</summary>
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
        => _content == null ? base.Write(writer) : throw new global::app.error.AppException(new global::app.error.@this(
            $"a message's {nameof(Content)} is a {_content.Peek().Type.Name}, not yet made the text the llm reads: it can't be written", "ContentNotText", 400));

    // made by this type's own birth, or why it declined
    private static async System.Threading.Tasks.Task<global::app.data.@this> Made(global::app.data.@this data,
        global::app.actor.context.@this context)
        => data.Success && await data.Value<@this>() is { } message ? context.Ok(message) : data;

    // A value that is no text yet (a dict or list its json, a file its content, a secret ****) as the text it is written
    // as; a text, a number or any other single value as it is.
    private static async System.Threading.Tasks.Task<global::app.data.@this> Text(global::app.data.@this data,
        global::app.actor.context.@this context)
    {
        var value = await data.Value();
        if (!data.Success) return data;
        if (value is global::app.type.item.image.@this or global::app.type.item.binary.@this)
            return context.Error(new global::app.error.@this(
                $"a message's {nameof(Content)} is text, and this is {value.Type.Name}: an image goes in the message's {nameof(Images)}",
                "ContentNotText", 400));
        if (value.IsLeaf && await global::app.View.Out.Secret(data, context) == null) return data;
        using var stream = new System.IO.MemoryStream();
        var written = await context.App.type.list["text"].kind.Encode(stream, data, context, global::app.View.Out);
        return written.Success
            ? context.Ok<global::app.type.item.text.@this>(System.Text.Encoding.UTF8.GetString(stream.ToArray())) : written;
    }

    /// <summary>A message is born from a text as the user's message with that content — a prompt written as text
    /// (<c>ask llm "say hi"</c>) is what the user says; a dict of its members is read as the record it is.</summary>
    public static @this? Create(object? raw) => raw switch
    {
        @this message => message,
        global::app.type.item.text.@this or string => new() { Role = "user", Content = raw.ToString() },
        _ => null,
    };
}
