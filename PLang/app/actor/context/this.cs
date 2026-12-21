using System.Collections.Concurrent;
using app;
using app.@event;
using Goal = app.goal.@this;
using Action = app.goal.step.action.@this;
using Setup = app.goal.setup.@this;
using TraceContext = app.actor.context.trace.@this;
using app.error;
using ActorType = app.actor.@this;
namespace app.actor.context;

/// <summary>
/// Request-level context for a single PLang execution.
/// Created per request/goal execution and contains execution-specific state. In a snapshot it writes its variables and
/// its calls, and is the context they read back in.
/// </summary>
public sealed class @this : IDisposable
{
    private readonly ConcurrentDictionary<string, object> _data = new(StringComparer.OrdinalIgnoreCase);
    private bool _disposed;

    /// <summary>
    /// Unique identifier for this execution context.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Per-context trace identity. Born with the Context. Used to group diagnostic
    /// output (trace JSON, LLM debug files) under a single id for one execution.
    /// Accessible from PLang as <c>%!trace.id%</c>.
    /// </summary>
    public TraceContext Trace { get; }

    /// <summary>
    /// Reference to the app.
    /// </summary>
    public app.@this App { get; }

    /// <summary>
    /// Variables for this execution.
    /// </summary>
    [global::app.Snapshot]
    public Variables Variable { get; }

    /// <summary>
    /// This context's calls — <c>%!call%</c>: the chain of frames running in it, each holding its own variables. Each
    /// context has its own (a task's child context too); a cross-actor call is a separate chain.
    /// </summary>
    [global::app.Snapshot]
    public global::app.call.list.@this call { get; }

    /// <summary>
    /// Whether this is an async execution.
    /// </summary>
    public bool IsAsync { get; set; }

    /// <summary>
    /// When this context was created.
    /// </summary>
    public DateTime CreatedAt { get; }

    /// <summary>
    /// Cancellation token for this execution. A context runs one flow at a time — a task runs in a child context
    /// of its own — so a deadline pushed here is this run's alone.
    /// </summary>
    public CancellationToken CancellationToken =>
        _cancellationStack.Count > 0 ? _cancellationStack.Peek().Token : (_cts?.Token ?? CancellationToken.None);
    private CancellationTokenSource? _cts;
    private readonly Stack<CancellationTokenSource> _cancellationStack = new();

    /// <summary>The context a task this context starts runs in, on <paramref name="runner"/>: its own calls, whose first
    /// frame keeps every write the task makes and reads through to this context's frames and memory, live; its own
    /// cancellation, by <paramref name="token"/>; its settings chained to this one's. The app is the same.</summary>
    public @this Child(ActorType runner, CancellationToken token)
        => new(App, runner, parent: this, parentToken: token);

    /// <summary>What <paramref name="actor"/> answers, running <paramref name="then"/> in this flow: right here when it
    /// is this context's own actor; else in a context made from this one (<see cref="Child"/>, a fresh memory, so no
    /// actor reads another's variables), which that actor runs and which ends with the run.</summary>
    internal async Task<data.@this> Run(ActorType actor, Func<@this, Task<data.@this>> then)
    {
        if (actor == Actor) return await then(this);
        using var made = Child(actor, CancellationToken);
        return await then(made);
    }

    /// <summary>
    /// Pushes a timeout CTS so all sub-calls use it. Used by the timeout.after modifier.
    /// </summary>
    public void PushCancellation(CancellationTokenSource cts) => _cancellationStack.Push(cts);

    /// <summary>
    /// Pops the timeout CTS, restoring the previous cancellation token.
    /// </summary>
    public void PopCancellation() { if (_cancellationStack.Count > 0) _cancellationStack.Pop(); }

    /// <summary>
    /// Parent context (if this is a child execution).
    /// </summary>
    public @this? Parent { get; }

    /// <summary>
    /// The actor that owns this context. Born with the context — every context
    /// is owned by exactly one actor, passed into the ctor.
    /// </summary>
    public ActorType Actor { get; }

    /// <summary>
    /// Test context — a Data with Properties for results, summary, etc.
    /// Set when --test flag is active. Accessible via %!test%.
    /// Properties are extensible — results, summary can be GoalCalls.
    /// </summary>
    public data.@this? Test { get; set; }

    /// <summary>
    /// Set during setup execution, null otherwise.
    /// Steps check this to implement run-once semantics.
    /// Propagates through goal.call since Goal.RunAsync uses the same context object.
    /// </summary>
    public Setup? Setup { get; set; }

    /// <summary>
    /// The settings this context reads now (the <c>%!%</c> door): the layer the step running here named for its own run
    /// (<see cref="global::app.call.@this.Layer"/>), found from the current frame outward up to the nearest goal frame,
    /// so a goal an event starts inside that step reads without it; else this context's own (<see cref="Scope"/>).
    /// Keys are the full tree path (e.g., "http.request.timeout"); a goal-local setting shadows an app-level one.
    /// </summary>
    public global::app.actor.setting.@this Setting
    {
        get
        {
            for (var frame = call.Current; frame != null; frame = frame.Caller)
            {
                if (frame.Layer is { } layer) return layer;
                if (frame.IsGoal) break;
            }
            return Scope;
        }
    }

    private global::app.actor.setting.@this? _setting;
    // This context's own settings, made at the first ask: chained to the parent context's own, or (at a root context) to
    // its actor's — so an in-memory read walks this → parents → the actor's → the system's → [Default]; never to a step's
    // layer, which is its frame's run's alone. The actor's own context's are the actor's: what it writes (the command
    // line, written as the system) every actor over it reads.
    private global::app.actor.setting.@this Scope
        => _setting ?? System.Threading.LazyInitializer.EnsureInitialized(ref _setting,
            () => Parent?.Scope is { } parent ? new(this, parent) : ReferenceEquals(this, Actor.Context) ? Actor.Setting : new(this, Actor.Setting));

    /// <summary>The permissions given to this execution for its run alone (a <c>y</c>): in memory, gone with it, never
    /// stored. A child reads through its parent's; a parent never sees a child's. Made at its first ask.</summary>
    internal global::app.module.permission.list.@this Given
        => _given ?? System.Threading.Interlocked.CompareExchange(ref _given, new(this), null) ?? _given;
    private global::app.module.permission.list.@this? _given;

    /// <summary>The json reader this context reads with — it holds only the context, so one serves every read here:
    /// made at its first ask.</summary>
    internal global::app.type.item.serializer.json Json
        => _json ?? System.Threading.Interlocked.CompareExchange(ref _json, new(this), null) ?? _json;
    private global::app.type.item.serializer.json? _json;

    /// <summary>
    /// What this context's file paths read and write once their gate has passed: the one it was born with,
    /// else its parent's, else the app's disk. A build checks a goal in a context born with the build's overlay.
    /// </summary>
    public global::app.type.item.path.file.filesystem.@this Filesystem { get; }

    public @this(app.@this app, ActorType owner, @this? parent = null, CancellationToken? parentToken = null,
        global::app.type.item.path.file.filesystem.@this? filesystem = null)
    {
        Id = Guid.NewGuid().ToString("N")[..12];
        App = app;
        Trace = new(app.type.list);
        Actor = owner;
        Filesystem = filesystem ?? parent?.Filesystem ?? app.filesystem;
        // its memory is born with it, in it
        Variable = new Variables(this);
        Parent = parent;
        CreatedAt = DateTime.UtcNow;
        var linkTo = parentToken ?? parent?.CancellationToken ?? app.ShutdownToken;
        _cts = CancellationTokenSource.CreateLinkedTokenSource(linkTo);

        // a frame's values are the app's types; what a push captures is this context's own settings, never a step's
        call = new(app.type.list, () => Scope);
    }

    // --- Value births ---
    // A Data is born FROM this context — never constructed context-less and stamped
    // later. The context is the one handle that's always in scope at a real birth
    // (handler result, %var% resolve, deserialize, LLM parse), so it owns the factory.

    /// <summary>An empty success Data, born with this context.</summary>
    public data.@this Ok() => new("", context: this);

    /// <summary>A success Data wrapping <paramref name="value"/>, born with this context.</summary>
    public data.@this Ok(object? value, global::app.type.@this? type = null)
        => new("", value, type, context: this);

    /// <summary>A typed success Data wrapping <paramref name="value"/>, born with this context.</summary>
    public data.@this<T> Ok<T>(T value, global::app.type.@this? type = null)
        where T : global::app.type.item.@this, global::app.type.item.ICreate<T>
        => new("", value, type, context: this);

    /// <summary>A present-null Data, born with this context.</summary>
    public data.@this Null(string name = "")
        => new(name, context: this);

    /// <summary>An error Data carrying <paramref name="error"/>, born with this context. An error
    /// meeting its first run here takes this context as where it happened.</summary>
    public data.@this Error(global::app.error.@this error)
    {
        error.Context ??= this;
        return new("", context: this) { Error = error };
    }

    /// <summary>A typed error Data carrying <paramref name="error"/>, born with this context. An error
    /// meeting its first run here takes this context as where it happened.</summary>
    public data.@this<T> Error<T>(global::app.error.@this error)
        where T : global::app.type.item.@this, global::app.type.item.ICreate<T>
    {
        error.Context ??= this;
        return new("", context: this) { Error = error };
    }

    /// <summary>
    /// Borns the Data result of a value computation: <c>Ok</c> on success, or — when the compute
    /// throws an <see cref="app.error.AppException"/> (a value op with no context of its own,
    /// e.g. arithmetic overflow) — the Error it carries. The third born-a-Data
    /// door beside <see cref="Ok{T}"/> / <see cref="Error{T}"/>.
    /// </summary>
    public data.@this<T> Data<T>(System.Func<T> compute)
        where T : global::app.type.item.@this, global::app.type.item.ICreate<T>
    {
        try { return Ok<T>(compute()); }
        catch (global::app.error.AppException ex) { return Error<T>(ex.Error); }
    }

    /// <summary>A not-found Data (present reference, <c>IsInitialized == false</c>), born with this context.</summary>
    public data.@this NotFound(string name = "") => data.@this.NotFound(name, this);

    /// <summary>
    /// Gets or sets a value in the execution context.
    /// </summary>
    public object? this[string key]
    {
        get => _data.TryGetValue(key, out var value) ? value : null;
        set
        {
            if (value == null)
                _data.TryRemove(key, out _);
            else
                _data[key] = value;
        }
    }

    /// <summary>
    /// Gets a typed value from the context.
    /// </summary>
    public T? Get<T>(string key)
    {
        if (_data.TryGetValue(key, out var value) && value is T typed)
            return typed;
        return default;
    }

    /// <summary>
    /// Sets a typed value in the context.
    /// </summary>
    public void Set<T>(string key, T value)
    {
        if (value == null)
            _data.TryRemove(key, out _);
        else
            _data[key] = value;
    }

    /// <summary>
    /// Checks if a key exists.
    /// </summary>
    public bool ContainsKey(string key) => _data.ContainsKey(key);

    /// <summary>
    /// Gets the module-scoped static dictionary for the given module namespace.
    /// Created on first access, persists for the lifetime of this context.
    /// Used by IStatic — actions in the same module share the same dictionary.
    /// </summary>
    public ConcurrentDictionary<string, object?> GetModuleStatic(string moduleNamespace)
    {
        var key = $"__static_{moduleNamespace}__";
        return (ConcurrentDictionary<string, object?>)_data.GetOrAdd(key,
            _ => new ConcurrentDictionary<string, object?>(StringComparer.OrdinalIgnoreCase));
    }

    // --- Data wrapper cache for structural types (Goal, Step, Action) ---
    // Per-execution: same domain object → same Data wrapper within this context.
    private readonly ConcurrentDictionary<object, data.@this> _wrapperCache = new();

    /// <summary>
    /// Gets or creates a cached Data&lt;T&gt; wrapper for a structural domain object.
    /// Ensures identity: same object → same wrapper within this execution context.
    /// </summary>
    public data.@this<T> GetOrCreate<T>(T key, Func<data.@this<T>> factory) where T : global::app.type.item.@this, global::app.type.item.ICreate<T>
    {
        var data = _wrapperCache.GetOrAdd(key, _ => factory());
        return (data.@this<T>)data;
    }

    // The events running in this context's current flow: an event doesn't run inside its own run, while a parallel flow
    // on the same context (its own async flow) runs it too. Set per flow: a flow forked from one running an event inherits
    // the set, and an event's run ending restores what the flow held before it.
    private readonly AsyncLocal<System.Collections.Immutable.ImmutableHashSet<global::app.@event.@this>?> _running = new();

    /// <summary>Marks <paramref name="event"/> running in this flow for as long as the answer is held: the run, which
    /// ends when disposed; null when the event already runs in this flow (what it starts may reach its moment again).</summary>
    internal IDisposable? Enter(global::app.@event.@this @event)
    {
        var running = _running.Value ?? System.Collections.Immutable.ImmutableHashSet<global::app.@event.@this>.Empty;
        if (running.Contains(@event)) return null;
        _running.Value = running.Add(@event);
        return new Entry(this, @event);
    }

    // An event's entry into this flow: disposing it takes the event out of the flow's running set.
    private sealed class Entry(@this context, global::app.@event.@this @event) : IDisposable
    {
        public void Dispose()
        {
            if (context._running.Value is { } running) context._running.Value = running.Remove(@event);
        }
    }

    /// <summary>
    /// Requests cancellation of this execution.
    /// </summary>
    public void Cancel()
    {
        _cts?.Cancel();
    }

    /// <summary>
    /// Execution duration.
    /// </summary>
    public TimeSpan Duration => DateTime.UtcNow - CreatedAt;

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;

        // Dispose any disposable items in the dictionary
        foreach (var value in _data.Values)
        {
            if (value is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
        _data.Clear();
    }
}
