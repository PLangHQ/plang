using System.Text.Json.Serialization;
namespace app.goal.step.action;

/// <summary>
/// A single action within a step — the LLM-mapped unit of execution.
/// Identifies the module and handler to invoke, with typed parameters, return mappings, and defaults.
/// </summary>
public partial class @this
{
    // An action is an item (this.Item.cs), written and read through its [Store] props.

    private global::app.module.@this? _module;

    /// <summary>The module this action belongs to — the element itself, not its name. Every
    /// construction door sets it; reading it unset means the action was built outside a door,
    /// which is a bug, so it throws rather than answering a half-built identity. Carries [Debug]
    /// only — the wire form is written explicitly by <c>Output</c>.</summary>
    [Debug, LlmBuilder, Snapshot]
    public global::app.module.@this Module
    {
        get => _module ?? throw new System.InvalidOperationException(
            $"action '{Name}' has no module — it was constructed outside a construction door.");
        internal set => _module = value;
    }

    [Store, LlmBuilder, Debug, Default, Snapshot]
    public string Name { get; internal set; } = "";

    /// <summary>Where this action stands in its step's code — what finds it there, beside its module and name. An action
    /// of no step (a catalog element) has none, and is written without it.</summary>
    [Snapshot]
    public virtual int? Index => Step?.Code.IndexOf(this);

    /// <summary>The action's own name — "read". It never borrows the module's identity; a site that
    /// wants the qualified form composes the two objects (<c>$"{a.Module}.{a.Name}"</c>).</summary>
    public override string ToString() => Name;

    /// <summary>The action's options. The module's action (<c>module[name]</c>), which holds its <see cref="Class"/>, asks
    /// it what they are, at the first need, and keeps one list, whoever asks at once; a step's action holds none, and
    /// has what its step set (the .pr's <c>"property"</c>).</summary>
    [JsonIgnore, LlmBuilder]
    public global::app.type.property.list.@this Property
    {
        get => _property ?? System.Threading.Interlocked.CompareExchange(ref _property,
            (Class == null ? null : Resolver?.Property) ?? new(), null) ?? _property;
        init => _property = value;
    }
    private global::app.type.property.list.@this? _property;

    /// <summary>What the build froze for the properties the step did not set (the .pr's
    /// <c>"default"</c>) — frozen so a later runtime that changes a <c>[Default]</c> runs the built
    /// program the same. Made at its first ask, empty: a catalog action holds none.</summary>
    [JsonIgnore]
    public global::app.type.property.list.@this Default
    {
        get => _default ?? System.Threading.Interlocked.CompareExchange(ref _default, new(), null) ?? _default;
        init => _default = value;
    }
    private global::app.type.property.list.@this? _default;

    /// <summary>The branch body of a control-flow action (the steps that run when this condition fires).
    /// Empty on every non-control-flow action — the fire gate is <c>Child.Count &gt; 0 &amp;&amp; truthy</c>.
    /// Both nesting forms land here: inline <c>if/elseif/else</c> (each condition action carries its body)
    /// and indented sub-step blocks (folded onto the gate action). A <c>step.list</c>, so it runs itself. Made at its
    /// first ask, empty.</summary>
    [Store, Debug, Default]
    public global::app.goal.step.list.@this Child
    {
        get => _child ?? System.Threading.Interlocked.CompareExchange(ref _child, new(_type), null) ?? _child;
        internal set => _child = value;
    }
    private global::app.goal.step.list.@this? _child;
    // the type of `Child`, the app's step list type, found at birth (the action's own type is `Type`)
    private readonly global::app.type.@this _type;

    /// <summary>This action, and every one in it: those it holds as a value or a clause's recovery, and its body's.</summary>
    [JsonIgnore]
    internal IEnumerable<@this> Every => [this, .. Action.SelectMany(held => held.Action.Every), .. Child.Items().SelectMany(step => step.Code.Every)];

    // `new`: this is the ACTION-cache flag (may this action's run result be
    // cached), a distinct concept from the item base's answer-keep rule —
    // which never applies here (an action's Ready() answers itself).
    [JsonIgnore]
    public new bool Cacheable { get; init; } = true;

    /// <summary>The class that runs this action — held by the module's catalog action, which is born from it; a
    /// program's action asks its module (<c>Module.Create</c>).</summary>
    [JsonIgnore]
    internal System.Type? Class { get; init; }

    /// <summary>
    /// A C#-composed action carrying provided params (via <c>app.Run</c>). Dispatch runs the
    /// normal path; the generated Resolve passes through the seed's *set* params (no round-trip)
    /// while filling the UNSET ones from setting → [Default]. Null on the .pr path.
    /// </summary>
    [JsonIgnore]
    public module.ICodeGenerated? Seed { get; init; }

    /// <summary>An action read or built field by field (a <c>.pr</c> row, a catalog element), born holding its type
    /// and its child step list's from <paramref name="types"/>, the app's type list (read at birth, never kept).</summary>
    public @this(global::app.type.list.@this types) : this(types, types[typeof(@this)]) { }

    /// <summary>An action of a role of its own (a clause, a keep, a loop), born holding <paramref name="type"/>.</summary>
    protected @this(global::app.type.list.@this types, global::app.type.@this type) : base(type)
    {
        _type = types[typeof(global::app.goal.step.list.@this)];
    }

    // its own moments, holding its clauses for every actor (on.error, on.cache, on.timeout): made as the first clause is
    // read after it; a copy holds none
    private global::app.@event.on.@this? _on;

    // its own moments, holding its clauses; one with no clause holds none, so its class's shared, closed ones
    private global::app.@event.on.@this Clauses => _on ?? global::app.@event.on.empty.Of(GetType());

    /// <summary>A copy is a new action: nothing is bound on it, its clauses' events would reach the actors and the app.
    /// It holds no moments of its own, so its class's shared ones.</summary>
    protected internal override global::app.type.item.@this Clone()
    {
        var copy = (@this)MemberwiseClone();
        copy._on = null;
        return Force.DeepCloner.DeepClonerExtensions.DeepClone(copy);
    }

    // what an actor's events hold this action's moments under: its catalog action's, the program's, a composed one's
    // and the catalog element's alike
    private @this Catalog => Module[Name] ?? this;

    /// <summary>
    /// The action a C#-composed <paramref name="seed"/> is — an operation one owner composes from another's
    /// (signing hashes, llm sends its request through http), run as an action so it stays observable: its
    /// frame, its <c>on.start</c>, a binding a program (or a mock) puts on it. Its module and name are the
    /// catalog's — the element registration made for the seed's class; the seed's set parameters pass through,
    /// the unset resolve from setting and <c>[Default]</c>. Born knowing the step that invoked it: composed and
    /// started together, the calling frame is this invocation's provenance (null at the boot edge, before any
    /// goal runs). Made as its own kind, <see cref="composed.@this"/>.
    /// </summary>
    private protected @this(module.ICodeGenerated seed, actor.context.@this context) : this(context.App.type.list)
    {
        var catalog = context.App.module[seed.GetType()]
            ?? throw new System.InvalidOperationException($"no module holds the action {seed.GetType().Name}");
        Module = catalog.Module;
        Name = catalog.Name;
        Seed = seed;
        Step = context.call.Step;
    }

    /// <summary>The frame this action runs in, pushed on <paramref name="stack"/>: an action a step holds runs in an
    /// action's frame, whose rest is the rest of its step's code.</summary>
    internal virtual global::app.call.@this Frame(global::app.call.list.@this stack, global::app.call.setting.@this setting, Variables? variables)
        => stack.Push(this, setting, variables);

    /// <summary>Whether this action holds its step's answer — what the actions before it produce (a <c>write to %x%</c>):
    /// a keep of <c>%!data%</c> does; no other action.</summary>
    [JsonIgnore]
    internal virtual bool IsAnswer => false;

    [JsonIgnore]
    public bool IsCondition =>
        string.Equals(Module.Name, "condition", StringComparison.OrdinalIgnoreCase) &&
        (string.Equals(Name, "if", StringComparison.OrdinalIgnoreCase)
      || string.Equals(Name, "elseif", StringComparison.OrdinalIgnoreCase)
      || string.Equals(Name, "else", StringComparison.OrdinalIgnoreCase));

    /// <summary>A condition action that continues a chain an if opened — an elseif or an else. It
    /// follows an if (or an elseif) in the same step, never stands first.</summary>
    [JsonIgnore]
    public bool IsBranch => IsCondition && !string.Equals(Name, "if", StringComparison.OrdinalIgnoreCase);

    /// <summary>Where this action stands in a condition chain: the if 0, an elseif 1, the else 2 (it
    /// closes the chain); null for an action that isn't a condition.</summary>
    [JsonIgnore]
    public int? Link => !IsCondition ? null
        : !IsBranch ? 0
        : string.Equals(Name, "else", StringComparison.OrdinalIgnoreCase) ? 2 : 1;

    /// <summary>The step this action belongs to — a BIRTH FACT for every action that is part of a
    /// PROGRAM: the reader builds the step shell first and hands it down at construction, so it is
    /// never stamped in afterwards. Null is not a repair hole, it is a real state: two kinds of
    /// action exist outside any program and therefore have no step — a catalog element (a
    /// module-minted descriptor), and a synthetic action composed in C# (<c>new action(new sign{...}, context)</c>,
    /// the signing/verify/ask seam) when it starts before any goal runs.</summary>
    [JsonIgnore, LlmBuilder, Snapshot]
    public Step? Step { get; init; }

    // Teaching prose (Description / Notes / Examples) is not stored on the action host — it lives
    // as lazy `file` handles on the class-zoom partial (this.Schema.cs), over
    // os/system/modules/{Module}/{Name}.{facet}.md. Templates read module-first + action through
    // those doors.


    /// <summary>
    /// The property the step set, by name; null when the step did not set it. The program is
    /// shared by every run: a run makes its own Data from the property (<c>Data(context)</c>).
    /// </summary>
    public global::app.type.property.@this? this[string name] => Property[name];

    /// <summary>Whether the step says this action runs on its own, <c>in parallel</c>, as it reads in
    /// <paramref name="context"/>.</summary>
    internal async System.Threading.Tasks.ValueTask<bool> IsParallel(actor.context.@this context)
        => this["parallel"]?.Data(context) is { } option
           && await option.Value<global::app.type.item.parallel.@this>() is { } parallel && parallel.IsTruthy();

    /// <summary>
    /// Starts this action, its own clauses around its catalog action's list for the running actor, in this order:
    /// one attempt (the actor's before events, the clauses begun, the dispatch, the clauses ended); on a failure its own
    /// <c>on error</c>, then the actor's error events; the actor's after events. A before that fails or cancels is the
    /// result; every after still runs on it.
    /// Context travels as parameter — actions are shared objects, not per-request.
    /// Owns its own callstack push/pop; what its handler throws is <see cref="Dispatch"/>'s to answer.
    /// </summary>
    public async Task<global::app.data.@this> Start(actor.context.@this context)
    {
        // ONE FRAME PER ACTION. The frame spans the action's whole run — its lifecycle events,
        // its modifiers, and its dispatch — not just the dispatch. A modifier recovering from a
        // failure (on.error) therefore runs INSIDE the frame that failed, which is where the
        // error already is: CallStack.Error / %!error% read it off the live chain, and marking it
        // Handled on that frame is what takes it out of play. When the Push wrapped dispatch only,
        // the frame died between the failure and the recovery that had to see it.
        global::app.call.@this call;
        var setting = await context.call.Setting();
        try { call = Frame(context.call, setting, context.Variable); }
        catch (global::app.error.CallStackOverflowException ex)
        {
            // The depth limit — trips at Push, before the frame is on the
            // stack, so the contract (returns Data, never throws) is held here.
            return context.Error(context.call.Overflow(ex, Step?.Goal, Step));
        }
        await using var _call = call;

        // its moments, the actor's events loaded first: a load that fails is this action's answer, a wait cancelled too
        global::app.@event.on.@this on;
        try { on = await context.Actor!.@event.On(Catalog, context.CancellationToken); }
        catch (global::app.error.AppException ex) { return context.Error(ex.Error); }
        catch (System.OperationCanceledException) { return context.Error(global::app.error.GoalError.Cancelled(context)); }
        var data = await Attempt(on, context);

        // The error outcome — after the attempt, so a cache stores only the real work and a recovery runs outside the
        // attempt's deadline: its own on error first, then the actor's error events. The first that takes the failure
        // answers (a retry, a recovery, an ignore); a failure none takes stands.
        if (!data.Success)
            data = await Clauses.error.before.Catch(this, data, context)
                ?? await on.error.before.Catch(this, data, context)
                ?? data;

        // what was answered in the place of something in here (a set, a failure) is this action's answer, and cancels nothing
        // further out: only a return on its way goes on as it is. It lies on the frame this action stands in, where a set
        // after it reads that this is what an event gave, and none of the action's own (variable.set)
        if (data is { Handled: true, Returned: false })
        {
            data.Handled = false;
            call.Caller?.SetItem(data);
        }

        // the actor's after events last, on the result as it stands
        data = await on.after.Start(this, data, context);

        if (data.Success) await Leave(data, context);
        return data;
    }

    /// <summary>What a run of this action leaves for the ones after it: <c>%!data%</c> is <paramref name="data"/>, its
    /// answer as its attempt settled it.</summary>
    internal virtual async System.Threading.Tasks.ValueTask Leave(global::app.data.@this data, actor.context.@this context)
        => await context.Variable.Set("!data", data);

    /// <summary>
    /// One attempt of this action, inside the frame <see cref="Start"/> pushed for it: the actor's before events (a
    /// policy runs even when the cache holds the answer), then the clauses, those the actor's events hold and its own,
    /// begun (timeout's deadline, the cache lookup), its dispatch, and the clauses that began ended (the cache stores the
    /// real result). A before that fails or answers in its place (a mock, on.cancel) is the attempt's result, and no
    /// clause begins; so is a clause that does (a cache hit). A retry (<c>on.error</c>) is another attempt in the same
    /// frame — the actor's before again, a fresh deadline, a fresh cache lookup; it asks for the actor's list itself, as
    /// on.error holds only the action.
    /// </summary>
    internal async Task<global::app.data.@this> Attempt(actor.context.@this context)
        => await Attempt(await context.Actor!.@event.On(Catalog), context);

    // One attempt with the actor's list for this action's catalog action, which Start asked for once.
    private async Task<global::app.data.@this> Attempt(global::app.@event.on.@this on, actor.context.@this context)
    {
        var frame = context.call.Current!;
        // the attempt before this one had clauses: this one takes its own
        if (frame.GetItem<global::app.goal.step.action.attempt.@this>() != null)
            frame.SetItem(new global::app.goal.step.action.attempt.@this(this));
        var answer = on.before.Count == 0 ? null
            : await on.before.Start(this, context, new global::app.data.@this("", new option(this, context), context: context));
        var isCancelled = answer is { Handled: true, Returned: false };
        if (answer is not ({ Success: false } or { Handled: true }))
            answer = await Clauses.before.Start(this, context, answer) ?? answer;
        // none when no clause was given
        var attempt = frame.GetItem<global::app.goal.step.action.attempt.@this>();
        if (attempt != null && answer is { Success: true, Handled: false })
            answer = await attempt.Begin(answer, context);
        global::app.data.@this data;
        if (answer is { Handled: true })
        {
            // a before's answer is this attempt's result. A clause's (a cache hit, the action's own answer) and a return on
            // its way are taken here; what an event gave is Start's to take
            data = answer;
            data.Handled = isCancelled;
        }
        else if (answer is { Success: false })
            data = answer;
        else
            data = await Dispatch(context, frame);
        // A failure is the action's whoever caused it (an event before it, a clause, its handler, its result as it
        // settles), and is put on its frame, where %!error% in its on.error reads it: here before the clauses end,
        // since one may answer another in its place or throw (a timeout, an outer deadline past), and what was cut off
        // is said by this one; and below, what they and the settling answer. A frame keeps an error once.
        if (data.Error is { } failure) frame.Record(failure, context);
        if (attempt != null) data = await attempt.End(data, context);
        // The result leaves the attempt as it is here, inside the frame: a reference is bound to what it names,
        // read where it is written (`return %!goal%` is this goal, `%Now%` the moment of the return, a call
        // argument the callee's), not where the caller opens it after the frame is gone. Nothing is read through
        // a value door, so a lazy source stays unread; a reference to nothing fails here, where on.error sees it.
        data = await data.Settle();
        if (data.Error is { } error) frame.Record(error, context);
        return data;
    }

    /// <summary>A program action of this catalog element's kind, in <paramref name="step"/> — a clause when this
    /// one is (the role was decided when its module registered it).</summary>
    internal virtual @this Program(global::app.goal.step.@this? step)
        => new(Module.App.type.list) { Module = Module, Name = Name, Step = step };

    // A step's code is a walk of its actions, each answering its own part. A step action runs and anchors
    // what follows it; a clause (clause.@this) overrides each part.

    /// <summary>Attaches this action to <paramref name="before"/>, the step action it follows — what the program's
    /// read does once <paramref name="code"/>, the chain both are in, is read. A step action attaches to nothing.</summary>
    internal virtual void Attach(@this? before, list.@this code) { }

    /// <summary>The actions after this one in its chain that it runs itself, so the chain never does — a loop's; null for
    /// any other action.</summary>
    [JsonIgnore]
    internal virtual list.@this? Body => null;

    /// <summary>Takes <paramref name="clause"/>, read after this action, on its own events — the one door to an item's
    /// own events: what the program binds when it is read stays on the item, and what is bound while it runs is held
    /// by the context that binds it.</summary>
    internal void Take(global::app.module.IClause handler, clause.@this clause) => handler.Bind(clause, _on ??= new(this));

    /// <summary>Takes <paramref name="clause"/>, run by <paramref name="handler"/>, into the attempt this action is in, which
    /// begins it and ends it: given in the clause's own call, under this action's. <paramref name="result"/> passes on as
    /// is.</summary>
    internal Task<global::app.data.@this> Take(@this clause, global::app.goal.step.action.attempt.IClause handler,
        global::app.data.@this result, actor.context.@this context)
    {
        var frame = context.call.Current!.Caller!;
        if (frame.GetItem<global::app.goal.step.action.attempt.@this>() is not { } attempt)
            frame.SetItem(attempt = new(this));
        attempt.Add(clause, handler);
        return Task.FromResult(result);
    }

    /// <summary>The event that runs this action when <paramref name="item"/>'s moment <paramref name="name"/> comes,
    /// <paramref name="when"/>, held by <paramref name="binder"/> (an <c>on.event</c> step's) for <paramref name="actor"/>,
    /// a sub app taking it in as <paramref name="sub"/> says: a call, which runs the goal it names.</summary>
    internal virtual global::app.@event.@this Event(global::app.type.item.@this item, string name, global::app.@event.When when,
        @this binder, actor.@this actor, global::app.@event.Sub sub)
        => new global::app.@event.call.@this(item, name, when, binder, actor, sub);

    /// <summary>Whether this action belongs to <paramref name="before"/>, the step action it follows (a clause does: it
    /// is that action's) — a step action is its own, so after a condition it stands beside it.</summary>
    internal virtual bool Belongs(@this? before) => false;

    /// <summary>Whether this action writes what <paramref name="before"/>, the step action it follows, answers back onto
    /// the variable that action reads — a keep may; no other action.</summary>
    internal virtual bool Updates(@this? before) => false;

    /// <summary>The step action the actions after this one belong to: this one, or — when this one belongs to the
    /// action before it — that one.</summary>
    internal @this? Anchor(@this? before) => Belongs(before) ? before : this;

    /// <summary>This action's turn in its step's chain, after <paramref name="result"/>: it starts, and its result
    /// is the chain's.</summary>
    internal virtual Task<global::app.data.@this> Follow(global::app.data.@this result, actor.context.@this context)
        => Start(context);

    /// <summary>What the build refuses in this action as it follows <paramref name="before"/>: nothing.</summary>
    internal virtual System.Threading.Tasks.ValueTask<global::app.error.@this?> Refuse(@this? before, actor.context.@this context) => default;

    /// <summary>This catalog action's place among a step's certain actions, in its pre-filled formal: a condition at
    /// its place in the chain (<see cref="Link"/>: if, elseif, else); a question (<see cref="IsQuestion"/>), on a step
    /// whose lone if it can be asked of (<paramref name="tested"/>), before the if — its answer is what the if tests
    /// (<c>file.exists(Path); condition.if(Left) { … }</c>); any other after them, in the body when the line nests.</summary>
    internal virtual int Place(bool tested) => Link ?? (tested && IsQuestion ? -1 : 3);

    /// <summary>This catalog action's place in a step's pre-filled formal: a step action after the ones before
    /// it; an if opens the body the step's other actions go into, when the line nests. One whose Start declares
    /// a value (not a bare <c>item</c>) produces what a keep in the same step keeps — but not a condition, whose
    /// verdict gates its body and is never kept, nor what an if tests (<see cref="IsTest"/>).</summary>
    internal virtual void Prefill(global::app.goal.step.pick.line.@this line, global::app.goal.step.pick.list.@this pick, string call)
        => line.Add(call, opens: Link == 0, produces: Link == null && !IsTest(pick) && Return is { } type && type.Name != "item");

    /// <summary>What this catalog action adds to a step's known code, <paramref name="line"/>, by what
    /// <paramref name="pick"/> knows of the step: its call, whose answer a keep in the step keeps when it runs for
    /// sure and no if tests it (<see cref="IsTest"/>).</summary>
    internal virtual Task Know(global::app.goal.step.pick.line.@this line, global::app.goal.step.pick.list.@this pick, actor.context.@this context)
    {
        line.Add($"{Module.Name}.{Name}()", opens: false, produces: !IsGate && !IsTest(pick));
        return Task.CompletedTask;
    }

    // Whether this catalog action's answer is what the step's if tests: a question, on a step pick sees an if in. So
    // nothing in the step keeps it.
    private bool IsTest(global::app.goal.step.pick.list.@this pick) => pick.IsCondition && IsQuestion;

    /// <summary>Why this action takes no <c>{ }</c> body; null for a condition, whose body it is.</summary>
    internal virtual string? Nest() => IsCondition ? null
        : $"`{Module.Name}.{Name}` contains no actions: only a condition takes {{ }} (its body); " +
          $"write the actions one after the other: {Module.Name}.{Name}(…); next.action(…)";

    /// <summary>
    /// Dispatches this action inside the frame <see cref="Start"/> pushed for it: mints its handler,
    /// resolves it, runs it, and answers a failure for <see cref="Attempt"/> to record. The frame is NOT created here — a
    /// retry dispatches again into the same frame, and a modifier recovering from a failure is still
    /// inside it.
    /// <para>The one place an action's exceptions are caught, OperationCanceledException too — on.timeout depends on it:
    /// it detects the timeout by its token's state and a failed result. Step.Start's catch DOES exclude OCE — that
    /// asymmetry is intentional.</para>
    /// </summary>
    private async Task<global::app.data.@this> Dispatch(
        actor.context.@this context, global::app.call.@this call)
    {
        // Uniform dispatch: always resolve the shell + run Resolve (the seam). A C#-composed
        // Seed (app.Run) rides on the entity and is read by the generated Resolve as the
        // pass-through for its set params — no separate skip-Resolve path.
        var (code, error) = Instance(context);
        if (error != null) return context.Error(error);

        // `code` is the catalog element's kept resolver (it never runs); Resolve builds the fresh, populated instance
        // that runs. `real` is kept for the catch path's parameter snapshot.
        module.ICodeGenerated? real = null;
        global::app.data.@this result;
        global::app.error.@this? fault = null;
        try
        {
            var (resolved, resolveErr) = await code!.Resolve(this, context);
            if (resolveErr != null) return context.Error(resolveErr);
            real = resolved;
            if (await Stale(real!) is { } stale) return context.Error(stale);
            result = await Missing(context) is { } missing ? context.Error(missing) : await real!.Start();
        }
        // a program's error that travelled as an exception is the action's answer, whole
        catch (global::app.error.AppException ex) { result = context.Error(ex.Error); }
        // any other is a C# fault, one plang didn't raise
        catch (Exception ex) when (ex is not (OutOfMemoryException or StackOverflowException))
        {
            fault = global::app.error.@this.FromException(ex);
            result = context.Error(fault);
        }
        // A failure — returned or thrown — carries the handler's parameters.
        if (result.Success || result.Error is not { } err) return result;
        var given = real?.SnapshotParams();
        err.Params ??= given;
        return result;
    }

    /// <summary>This action, instantiated — the live object carrying its typed parameters and
    /// Run. The action asks the module element it HOLDS for its own name; no registry re-resolves
    /// strings. A name the module doesn't carry, a property its element doesn't have (a .pr built
    /// before the property went — run without it, the action would do something else), or an
    /// entry that isn't code-generated, comes back as a keyed error.</summary>
    public (module.ICodeGenerated? Code, global::app.error.@this? Error) Instance(
        actor.context.@this context)
    {
        if (Module[Name] is not { } element)
            return (null, global::app.error.ActionError.NotFound($"Action '{Module}.{Name}'"));
        if (Unknown(element) is [var unknown, ..])
            return (null, new global::app.error.ActionError(
                $"{Module}.{Name} has no property {unknown.Name}; rebuild the goal", "UnknownProperty", 400));

        var code = element.Resolver;
        return code == null
            ? (null, new global::app.error.ActionError(
                $"Action '{Module}.{Name}' does not implement ICodeGenerated", "ActionError", 500))
            : (code, null);
    }

    // The properties this action holds that its catalog element doesn't (a .pr built before a property went): a fact of
    // this loaded action against the catalog, judged once; empty when none.
    private List<global::app.type.property.@this> Unknown(@this element) => _unknown ?? Judged(element);
    private List<global::app.type.property.@this>? _unknown;

    // The judgement Unknown keeps, made the first time (its capture lives here, so a later ask makes nothing).
    private List<global::app.type.property.@this> Judged(@this element)
        => System.Threading.Interlocked.CompareExchange(ref _unknown,
            Property.Where(p => element.Property[p.Name] == null).ToList(), null) ?? _unknown!;

    /// <summary>The handler of this catalog action's class that resolves its runs (<c>Resolve</c> answers each run's own,
    /// its parameters bound): made at the class's first run, with its module's own app's System context — never a run's,
    /// so no sub app is held — and kept; it never runs itself. Null when the class isn't code-generated.</summary>
    internal module.ICodeGenerated? Resolver
        => _resolver ?? System.Threading.Interlocked.CompareExchange(ref _resolver,
            Create(Module.App.actor.list.System.Context), null) ?? _resolver;
    private module.ICodeGenerated? _resolver;

    /// <summary>The runnable this catalog action is: its class, born with <paramref name="context"/>. Null when the class
    /// isn't code-generated, and for a step's action, which holds none.</summary>
    internal module.ICodeGenerated? Create(actor.context.@this context)
        => typeof(module.ICodeGenerated).IsAssignableFrom(Class)
            ? (module.ICodeGenerated)System.Activator.CreateInstance(Class, context)! : null;

    /// <summary>What a value the build wrote in a type its option no longer is answers — the step's own (file.read's
    /// <c>Template</c> written <c>true</c>, a choice now) or a default it froze (list.split's <c>Empty</c>): rebuild the
    /// goal. The handler's own literal read judges it (its <c>Parse</c>, the run's typed door: a selected name, a
    /// variable, a template are never judged). A fact of this loaded action against the catalog, judged once.</summary>
    private Task<global::app.error.@this?> Stale(module.ICodeGenerated handler)
    {
        return _stale ??= Judged();

        async Task<global::app.error.@this?> Judged()
            => handler is global::app.module.IClass @class ? (await @class.Parse()).FirstOrDefault(declined => declined.Key == "Stale") : null;
    }

    private Task<global::app.error.@this?>? _stale;

    /// <summary>Why the step stops when the option <paramref name="name"/> holds nothing, and has no setting and no
    /// default; null when it may be left out.</summary>
    internal global::app.error.@this? Refusal(string name) => Module[Name]?.Property[name] is not { Required: true } ? null
        : new global::app.error.ServiceError($"Required property '{name}' is missing or null", Step!, "MissingRequiredProperty", 400);

    /// <summary>Why this action can't run as it stands: the first variable the step's options read, in the order the
    /// action declares them, that isn't there (<see cref="global::app.type.item.variable.@this.Missing"/>); null when
    /// each is. The variable is asked, never the option, which stays unopened and as the step wrote it. Asked before the
    /// action's handler starts, and by a clause's event before the clause runs.</summary>
    internal async System.Threading.Tasks.ValueTask<global::app.error.@this?> Missing(actor.context.@this context)
    {
        // a fact of this loaded action, found once
        var variables = _variable ??= Variable(context).ToArray();
        foreach (var variable in variables)
            if (await variable.Missing(context) is { } missing) return missing;
        return null;
    }

    /// <summary>The variables the step's options read, in the catalog's order: not one an option names (where a set
    /// writes), nor one in a list of names the step writes out (a static route's addresses), nor one in an action held as
    /// a value.</summary>
    internal IEnumerable<global::app.type.item.variable.@this> Variable(actor.context.@this context)
        => (Module[Name]?.Property ?? []).Where(property => !property.IsName
                && (property.Type.Element is not { IsName: true } || this[property.Name]?.Value is { IsVariable: true }))
            .SelectMany(property => this[property.Name]?.Variable(context) ?? []);
    private global::app.type.item.variable.@this[]? _variable;

    /// <summary>This action bound: its handler minted and its parameters bound as typed views —
    /// nothing resolved. What the build pass needs to ask the handler, and what a runner needs to read
    /// a held action's own properties.</summary>
    public async Task<(module.ICodeGenerated? Handler, global::app.error.@this? Error)> Bind(
        actor.context.@this context)
    {
        var (code, error) = Instance(context);
        if (error != null) return (null, error);
        return await code!.Resolve(this, context);
    }
}
