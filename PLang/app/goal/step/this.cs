using System.Text.Json.Serialization;
using app.actor.context;
using app.data;
using app.module;

namespace app.goal.step;

/// <summary>
/// Represents a step within a goal for App.
/// </summary>
public sealed partial class @this
{
    // A step is an item (this.Item.cs), written and read through its [Store] props.


    [Store, Out, LlmBuilder, Debug, Default, Snapshot]
    public int Index { get; internal set; }

    [Store, Out, LlmBuilder, Debug, Default]
    public string Text { get; internal set; } = "";

    /// <summary>How this step is named where it is shown — its index, and its goal's name when it has one
    /// (<c>[3] of Start</c>).</summary>
    internal string Label => Goal is { } goal ? $"[{Index}] of {goal.Name}" : $"[{Index}]";

    /// <summary>
    /// Text of the prior-build step that produced this step's Actions. Set by
    /// Goal.Merge when actions are carried over from an existing .pr. Used
    /// by the builder prompt to decide between @known (PriorText == Text) and
    /// @hint (PriorText != Text). Transient — not serialized to .pr.
    /// </summary>
    [JsonIgnore]
    public string? PriorText { get; internal set; }

    /// <summary>The step is cached: its text is the prior build's, word for word, and it holds that
    /// build's code (goal.Merge). A cached step is not asked again — not of the decider, not of the
    /// LLM — and its code stands. Build-time only.</summary>
    [JsonIgnore]
    [LlmBuilder]
    public bool IsCached => PriorText != null && PriorText == Text && Code.Count > 0;

    // an action call at the start of the text: module.action(
    private static readonly System.Text.RegularExpressions.Regex FormalHead = new(@"^[a-z]+\.[A-Za-z_]+\(",
        System.Text.RegularExpressions.RegexOptions.NonBacktracking);

    /// <summary>The step is written in formal — its text is its code. It is read as written, with every
    /// check an answer's line gets, and asked of no one: not the decider, not the LLM. Build-time only.</summary>
    [JsonIgnore, LlmBuilder]
    public bool IsFormal => FormalHead.IsMatch(Text);

    /// <summary>The step needs no answer: it is cached, or its own text is its code. Build-time only.</summary>
    [JsonIgnore]
    public bool IsAnswered => IsCached || IsFormal;

    /// <summary>Where the step is written: its line in the .goal file and its indent.</summary>
    [Store, Out, LlmBuilder, Debug, Default]
    public global::app.goal.step.line.@this Line { get; internal set; } = new();

    [Store, Out, LlmBuilder, Debug, Default]
    public string? Comment { get; internal set; }

    /// <summary>A step, born holding its type and its code and property lists from <paramref name="types"/>, the app's type list
    /// (read at birth, never kept).</summary>
    public @this(global::app.type.list.@this types) : base(types[typeof(@this)])
    {
        _code = new(types[typeof(global::app.goal.step.action.list.@this)]);
        Warning = new(types);
        property = new(types[typeof(global::app.type.item.property.list.@this)]);
    }

    private global::app.goal.step.action.list.@this _code;
    /// <summary>The step's code: the actions it runs, as the .pr holds them under <c>code</c>.</summary>
    [Store, Out, LlmBuilder, Debug, Default]
    public global::app.goal.step.action.list.@this Code
    {
        // A plain slot. Every action in it was born knowing this step — the reader constructs the
        // step shell first and hands it down, so there is nothing to repair on read.
        get => _code;
        internal set => _code = value;
    }

    /// <summary>The actions it runs each time its goal runs: none when it stands under another step, which may not run it.</summary>
    internal IEnumerable<global::app.goal.step.action.@this> Always => Line.Indent > 0 ? [] : Code.Items();

    private global::app.goal.step.pick.list.@this? _pick;
    /// <summary>The decider's reading of this step — its answers and the picks they mean. Build-time
    /// only: not stored in the .pr.</summary>
    [JsonIgnore, LlmBuilder]
    public global::app.goal.step.pick.list.@this Pick => _pick ??= new(this);

    /// <summary>
    /// Computed hash of the step text. Used by Setup for idempotency tracking.
    /// </summary>
    [JsonIgnore]
    public string? Hash => string.IsNullOrEmpty(Text) ? null
        : Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(Text))).ToLowerInvariant();

    [Store, Out, LlmBuilder, Debug, Default]
    public string? Intent { get; internal set; }

    /// <summary>Tag set by enrichResponse: "known" (prior text matched), "hint" (text changed, prior available), or "new".</summary>
    [Store, Out, Debug, Default]
    public string? Source { get; internal set; }

    [Store, Out, Debug]
    public global::app.warning.list.@this Warning { get; private set; }

    /// <summary>Why this step has no code: the reasons that refuse it, or what of its answer was not confirmed, one
    /// cause each in its <c>list</c>. Null for a step that built. A goal holding a step with an Error
    /// does not start. Written, it tells its goal, which judges its steps again at its next start.</summary>
    [Store, Out, Debug]
    public global::app.error.@this? Error
    {
        get => _error;
        internal set
        {
            _error = value;
            Goal?.Changed();
        }
    }
    private global::app.error.@this? _error;

    /// <summary>The goal this step belongs to — a BIRTH FACT. The reader constructs the goal shell
    /// first and hands it to each step at construction, so this is set once and never reassigned.
    /// <c>init</c> is the enforcement: there is no stamping it in afterwards, and no repair getter.</summary>
    [JsonIgnore, LlmBuilder, Snapshot]
    public global::app.goal.@this Goal { get; init; } = null!;

    /// <summary>The list that holds this step — its goal's steps, or the body of the action it sits in: the list says
    /// so as it takes the step in (a step read from a .pr is born holding it).</summary>
    [JsonIgnore]
    public global::app.goal.step.list.@this List { get; internal set; } = null!;

    /// <summary>
    /// Starts this step through its moments for the running actor: what is bound before it, then its actions, then what
    /// is bound after it. A before that fails or cancels is the result: the actions don't
    /// start, every after still runs on it. Error handling, caching, and timeouts are per-action modifiers, not
    /// step-level.
    /// </summary>
    public async Task<data.@this> Start(actor.context.@this context)
    {
        // The step's own frame spans its whole run — what is bound before and after it, and its actions — so the
        // step in play is this one throughout, and back to the caller's the moment it ends.
        global::app.call.@this frame;
        var setting = await context.call.Setting();
        try { frame = context.call.Push(this, setting); }
        catch (global::app.error.CallStackOverflowException ex)
        {
            return context.Error(context.call.Overflow(ex, Goal, this));
        }
        await using var _frame = frame;

        var on = await context.Actor!.@event.On(this);
        // nothing is sent to a step, so what is bound before it is handed the step
        var answer = on.before.Count == 0 ? null : await on.before.Start(this, context, context.Ok(this));
        // action.list owns the chain loop, its fire, and a program's error that travels as an exception
        var isAnswered = answer is { Success: false } or { Handled: true };
        var result = isAnswered ? answer! : await Code.Start(context);
        if (isAnswered) result.Handled = false;
        return await on.after.Start(this, result, context);
    }


    /// <summary>
    /// Merges LLM-derived fields from another step onto this step.
    /// Structural fields (Text, Index, Line) are untouched.
    /// </summary>
    public void Merge(Step from)
    {
        if (from.Code.Count > 0)
            _code = from.Code;   // take the node — from is discarded; the graph is read-only after load

        if (from.Warning.CountRaw > 0)
            Warning = from.Warning;   // take the node, as the code above
    }

    public override string ToString() => $"[{Index}] {Text}";
}
