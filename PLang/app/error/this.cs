using app.actor.context;
using Goal = app.goal.@this;
using Call = app.call.@this;
using Action = app.goal.step.action.@this;

namespace app.error;

/// <summary>
/// An error — the one error type; its kinds (ServiceError, ActionError, …) derive from it.
/// Captures execution context (step, goal) when provided.
///
/// <para>An error IS a plang value (<c>item</c>): when it rides as a VALUE — the
/// <c>%!error%</c> view, the errors-trail, a re-raised <c>throw %!error%</c>, a
/// snapshot capturing an error — it renders and navigates itself, with no
/// wrapper and no <c>clr</c>/<c>TypedValueNode</c> carrier. Its members
/// (<c>Message</c>, <c>Key</c>, <c>Detail</c>, the causing <c>list</c>) navigate
/// directly. The value-face is independent of <c>Data.Error</c>, the sidecar
/// failure channel on the envelope.</para>
/// </summary>
[global::app.Attributes.PlangType("error")]
public class @this : global::app.type.item.@this, global::app.type.item.ICreate<Error>, global::app.type.item.IMatch<Error>,
    global::app.type.item.ICurrent<Error>, global::app.type.item.ILoad<Error>,
    global::app.type.item.IList<Error, global::app.error.list.@this>
{
    /// <summary>Every error, whichever its class, is of the type <c>error</c>. Its makers have no app (an owner
    /// throws, a handler builds it), so it holds a type built from the class.</summary>
    protected internal override global::app.type.@this Type => new(typeof(Error));

    /// <summary>An error is the record of where a run failed — its context, its frames, its callback: a copy of it is it
    /// (a structural copy would copy the context, and with it the app).</summary>
    protected internal override global::app.type.item.@this Clone() => this;

    /// <summary>The error in play for the asker (<c>%!app.error.current%</c>) — its call stack's, not yet handled.</summary>
    public static Error? Current(global::app.actor.context.@this context) => context.call.Error;

    /// <summary>The app holds no errors of its own: every error is an asker's.</summary>
    public static global::app.error.list.@this List(global::app.@this app) => new(app.type.list[typeof(global::app.error.list.@this)]);

    /// <summary>The errors the asker sees (<c>%!app.error.list%</c>) — every error on its call stack, handled or not.</summary>
    public static global::app.error.list.@this? Of(global::app.actor.context.@this context) => context.call.Audit;

    /// <summary>A key names this error by its id or its key (<c>%!app.error["DiskFull"]%</c>).</summary>
    public System.Threading.Tasks.ValueTask<Error?> Match(string key)
        => System.Threading.Tasks.ValueTask.FromResult(
            string.Equals(Id, key, StringComparison.OrdinalIgnoreCase) || string.Equals(Key, key, StringComparison.OrdinalIgnoreCase)
                ? this : null);

    /// <summary>An error is not a payload to convert: asked to become another type, it stays the answer —
    /// primary on the binding, the mismatch on its chain. Asked as what it already is, it passes.</summary>
    public override bool Refuses(global::app.type.@this asked, global::app.data.@this data)
    {
        if (Is(asked)) return false;
        list.Add(new Error($"%{data.Name}% holds an error — '{asked.Name}' cannot be created from it.", "TypeMismatch", 400));
        data.Fail(this);
        return true;
    }

    /// <summary>The number it is found by (<c>%!error.id%</c>): what a visitor is told of an error that isn't theirs to
    /// read.</summary>
    [global::app.LlmBuilder]
    public string Id { get; }
    [global::app.LlmBuilder]
    public string Message { get; }
    [global::app.LlmBuilder]
    public new string Key { get; }
    /// <summary>The outcome's code and its reason — <c>%!error.status%</c>, <c>%!error.status.code%</c>.</summary>
    [global::app.LlmBuilder]
    public global::app.type.item.status.@this Status { get; }
    /// <summary>How the programmer fixes it. Born with the error, or attached when a handler re-raises
    /// it (<c>- throw %!error%, fix suggestion %fix%</c>) — the same error, now with its fix.</summary>
    [global::app.LlmBuilder]
    public string? FixSuggestion { get; internal set; }
    [global::app.LlmBuilder]
    public string? HelpfulLinks { get; init; }
    [global::app.LlmBuilder]
    public DateTime CreatedUtc { get; }
    /// <summary>The C# exception behind the error, when one is: C#'s alone — plang reads it as <see cref="Trace"/>.</summary>
    internal Exception? Exception { get; init; }
    /// <summary>The C# exception behind the error as text — its C# type, its message and where it was thrown
    /// (<c>%!error.trace%</c>); null when no exception is behind it.</summary>
    [global::app.LlmBuilder]
    public string? Trace => Exception is { } ex ? $"{ex.GetType().FullName}: {ex.Message}\n{ex.StackTrace}" : null;
    /// <summary>
    /// Arbitrary structured context about the failure. Providers attach things
    /// like raw LLM responses, HTTP status bodies, parse positions, etc. Exposed
    /// to PLang goals via %!error.detail.KEY% so error handlers can report
    /// rich context without the provider having to extend the error class.
    /// </summary>
    [global::app.LlmBuilder]
    public global::app.type.item.dict.@this? Detail { get; set; }
    /// <summary>
    /// Snapshot of the parameters as they arrived at the failing handler — the .pr
    /// raw value/type and the resolved final value for each. Populated by the
    /// call frame (call.Start) whenever a handler returns an error. Lets you
    /// see "this is what the handler saw" without re-running with a debug flag.
    /// </summary>
    [global::app.LlmBuilder]
    public List<ParamSnapshot>? Params { get; set; }

    /// <summary>
    /// Typed value(s) attached to the failure — the thing thrown
    /// (<c>- throw %order%, %item%</c>) or a payload a handler chooses to carry.
    /// Held as the intact <see cref="data.@this"/> (a plang <c>list</c>) so the values
    /// keep their type and render/navigate in full (<c>%!error.data%</c>,
    /// <c>%!error.data[0]%</c>) instead of being flattened to a string. Distinct from
    /// <see cref="Message"/> (the human line) and <see cref="Detail"/> (provider
    /// diagnostic context).
    /// </summary>
    [global::app.LlmBuilder]
    public global::app.data.@this<global::app.type.item.list.@this>? Data { get; init; }

    /// <summary>The errors that CAUSED this one — empty when nothing did. "file.read is not valid"
    /// holds the missing parameters that made it so; an error raised while handling another holds
    /// that one. Never null, so a reader never guards before walking it. <c>init</c> so a producer
    /// can hand the causes in whole: <c>new ActionError(…) { Action = this, list = causes }</c>.</summary>
    [global::app.LlmBuilder]
    public List<Error> list { get; init; } = new();

    /// <summary>The error writes itself, in every view — its flat wire shape: what it is (id, message, key, status,
    /// when, its fix and links) and the errors that caused it, each written through the writer's kind. What kind of
    /// error it is, its key says. The live back-references that can't round-trip (Exception, Step, Goal, call)
    /// are dropped — the snapshot's <c>call.current</c> carries the chain. Its reader (<c>error/serializer/Reader</c>)
    /// reads it back.</summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        writer.BeginObject();
        writer.Name("id");          writer.String(Id);
        writer.Name("message");     writer.String(Message);
        writer.Name("key");         writer.String(Key);
        writer.Name("status");      await Status.Output(writer);
        writer.Name("createdUtc");  writer.DateTime(CreatedUtc);
        if (FixSuggestion != null) { writer.Name("fixSuggestion"); writer.String(FixSuggestion); }
        if (HelpfulLinks != null)  { writer.Name("helpfulLinks");  writer.String(HelpfulLinks); }
        WriteSpecific(writer);
        if (list is { Count: > 0 })
        {
            writer.Name("list");
            writer.BeginArray(list.Count);
            foreach (var c in list) await c.Output(writer);
            writer.EndArray();
        }
        writer.EndObject();
    }

    /// <summary>Subtypes add their own wire fields here — written mid-object, after the
    /// common fields and before <c>errorChain</c>. Base errors have none.</summary>
    protected virtual void WriteSpecific(global::app.type.format.IWriter writer) { }

    private System.Threading.Tasks.Task<global::app.data.@this<global::app.snapshot.@this>>? _callback;

    /// <summary>
    /// PLang surface <c>%!error.callback%</c> resolves through here (a member that asks only its asker,
    /// <paramref name="context"/>; the run it takes is this error's own). The first ask takes
    /// <c>app.Snapshot(this)</c> on the App the error's own <see cref="Context"/> belongs to — the run as it stands when
    /// the handler takes it, its call standing where the error happened (<see cref="call"/>: the live stack has
    /// unwound past the failing action by handler time) — as the bytes the app takes it as, its node (which a resume goes on
    /// from, <see cref="app.snapshot.@this.Resume"/>, as an ask's does) those bytes opened. Taken once per Error — asking
    /// twice answers the same Data. An error with no context holds no run — it wasn't raised inside one, or it came back
    /// from a stored state (which keeps its key, message, status and causes, not its run): there is nothing to resume, so
    /// it has no callback (<c>NoCallback</c>). One raised inside a task answers the snapshot's refusal
    /// (<c>SnapshotInTask</c>).
    /// </summary>
    [global::app.LlmBuilder]
    public System.Threading.Tasks.Task<global::app.data.@this<global::app.snapshot.@this>> Callback(actor.context.@this context)
    {
        if (_callback != null) return _callback;
        // an error that holds no run answers so, to its asker
        if (Context == null)
            return System.Threading.Tasks.Task.FromResult(context.Error<global::app.snapshot.@this>(new Error(
                $"error '{Key}' holds no run (it wasn't raised inside one, or it came back from a stored state), so it has no callback to resume.",
                "NoCallback", 400)));
        return _callback = Save(Context);

        async System.Threading.Tasks.Task<global::app.data.@this<global::app.snapshot.@this>> Save(actor.context.@this run)
        {
            var data = await run.App.Snapshot(this, run);
            if (data.Success) data.Snapshot = await data.Value() as global::app.snapshot.@this;
            return data;
        }
    }
    /// <summary>The action it happened in: the one it was born about (a build's, a validation's), else its call's.</summary>
    public Action? Action { get => _action ?? call?.Action; set => _action = value; }
    private Action? _action;
    /// <summary>The step it happened in: the one it was born about, else its call's — the frame that observed an error
    /// born about a step is only where it was seen.</summary>
    [global::app.LlmBuilder]
    public Step? Step { get => _step ?? call?.Step; set => _step = value; }
    private Step? _step;
    /// <summary>The goal it happened in: the one it was born about, else its step's, else its call's.</summary>
    [global::app.LlmBuilder]
    public Goal? Goal { get => _goal ?? _step?.Goal ?? call?.Goal; set => _goal = value; }
    private Goal? _goal;
    /// <summary>The call it happened in; its callers are the call's own (<c>call.list</c>).</summary>
    [global::app.LlmBuilder]
    public Call? call { get; set; }
    /// <summary>The variables as they were when the error happened — each variable's Data whole,
    /// keyed by name (<c>%!error.Variables.foo%</c>). Captured by the frame that records the error, when the
    /// error keeps them (<see cref="Keeps"/>); null otherwise (variables can hold secrets).</summary>
    [global::app.LlmBuilder]
    public global::app.type.item.dict.@this? Variables { get; set; }

    /// <summary>True when this error is that nobody could answer an ask (a closed input) — a consent asked of no one
    /// is refused, not failed.</summary>
    public virtual bool Unanswered => false;

    /// <summary>True when a step of the program made this error (<c>throw "sold out", status 409</c>): what it says is said
    /// on purpose. One a step only throws on keeps what it was born as.</summary>
    internal bool IsThrown { get; init; }

    /// <summary>Whether this error keeps the variables as they are when it is recorded — an error keeps them
    /// under <c>--debug</c> only; an assertion always does (its report shows them).</summary>
    protected internal virtual bool Keeps(actor.context.@this context) => context.App.debug?.Enabled.Value == true;

    /// <summary>
    /// The execution context where this error occurred. Used by verbose debug to dump variables.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public actor.context.@this? Context { get; set; }

    /// <summary>This error placed where <paramref name="frame"/> observed it, in <paramref name="context"/>: the call it
    /// happened in (its step, goal and callers are the call's) and its context unless it already holds them, and the variables as they are when it keeps
    /// them. Where an error happened is known only where it is observed, so it is placed there.</summary>
    internal void At(Call frame, actor.context.@this context)
    {
        call ??= frame;
        Context ??= context;
        if (Variables == null && Keeps(context)) Variables = context.Variable.Snapshot();
    }

    /// <summary>
    /// Creates an error with a message. Use for errors not tied to a specific execution context.
    /// </summary>
    public @this(string message, string key = "Error", global::app.type.item.status.@this? status = null)
    {
        Id = Guid.NewGuid().ToString("N")[..12];
        Message = message;
        Key = key;
        Status = status ?? 400;
        CreatedUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Read-back ctor — reconstructs an Error from the wire with its original
    /// <see cref="Id"/> and <see cref="CreatedUtc"/> preserved (both are otherwise
    /// set only at first construction). The live back-references (Step, Goal,
    /// call, Exception) are intentionally NOT restored: the snapshot's
    /// <c>call.current</c> already carries the chain, and a live Exception / Goal
    /// object graph cannot round-trip.
    /// </summary>
    private @this(string id, string message, string key, global::app.type.item.status.@this status, DateTime createdUtc)
    {
        Id = id;
        Message = message;
        Key = key;
        Status = status;
        CreatedUtc = createdUtc;
    }

    /// <summary>
    /// An error read back from its written form — the read-back ctor with the init-only advisory fields and
    /// the errors that caused it.
    /// </summary>
    internal static Error Restore(string id, string message, string key, global::app.type.item.status.@this status,
        DateTime createdUtc, string? fixSuggestion, string? helpfulLinks, List<Error>? causes = null)
        => new Error(id, message, key, status, createdUtc)
        {
            FixSuggestion = fixSuggestion,
            HelpfulLinks = helpfulLinks,
            list = causes ?? new(),
        };

    /// <summary>
    /// Creates an error tied to a specific step; its goal is the step's.
    /// </summary>
    public @this(string message, Step? step, string key = "Error", global::app.type.item.status.@this? status = null)
        : this(message, key, status)
        => Step = step;

    /// <summary>
    /// Creates an error from an execution context: the call it happened in, whose step, goal and callers it reads.
    /// </summary>
    public @this(string message, actor.context.@this context, string key = "Error", global::app.type.item.status.@this? status = null)
        : this(message, key, status)
    {
        Context = context;
        call = context.call.Current;
    }

    /// <summary>
    /// The one door from an exception to an Error. A program's error that travelled as an exception is its own
    /// Error, whole ("PrFormatOutdated", "GoalNotFound"). Any other exception is one plang didn't raise — a C#
    /// fault — and has no program key: <c>ServiceError</c> (500), its message naming the exception's type.
    /// </summary>
    public static Error FromException(Exception ex)
    {
        if (ex is AppException exception) return exception.Error;
        return new ServiceError($"{ex.GetType().Name}: {ex.Message}", "ServiceError", 500) { Exception = ex };
    }

    /// <summary>The last-resort line, <c>[Key] Message</c>: for when the error cannot be shown by
    /// <c>/system/error/Show</c> (the show itself failed, or the app never started).</summary>
    public override string ToString() => $"[{Key}] {Message}";
}
