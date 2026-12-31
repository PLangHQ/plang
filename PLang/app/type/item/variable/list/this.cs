using System.Collections.Concurrent;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Force.DeepCloner;
using app.actor.context;

namespace app.type.item.variable.list;

/// <summary>
/// Thread-safe variable storage for App. This is the STORE (a collection), not a value
/// type — the "variable" type name belongs to variable.@this (the raw-name value); this
/// class must not claim it, or App.Type["variable"] shadows the name-object.
/// </summary>
public partial class @this
{
    /// <summary>How two variable names compare: a name is the same variable whatever its case (<c>%Greeting%</c> is
    /// <c>%greeting%</c>).</summary>
    internal static readonly StringComparer Comparer = StringComparer.OrdinalIgnoreCase;

    // A name the system keeps (`!data`, `!event`, `!app`): never a program's variable, so a listing, a clear, a
    // clone or a snapshot of the program's leaves it out.
    private bool IsSystem(string name) => name.StartsWith('!');

    // What this memory holds by name, made at its first write: a memory nothing is set in holds none.
    private ConcurrentDictionary<string, data.@this>? _rows;

    // The rows a write lands in — made, the first made kept, on the first.
    private ConcurrentDictionary<string, data.@this> Rows
        => System.Threading.LazyInitializer.EnsureInitialized(ref _rows, static () => new(Comparer));

    // What this memory holds by name as it stands, for a read: nothing until the first write.
    private IReadOnlyDictionary<string, data.@this> _variables
        => (IReadOnlyDictionary<string, data.@this>?)System.Threading.Volatile.Read(ref _rows)
           ?? System.Collections.Immutable.ImmutableDictionary<string, data.@this>.Empty;
    private readonly actor.context.@this _context;

    /// <summary>How deep a chain of references this flow is resolving (a variable holding a variable…) —
    /// the variable's read counts it, and a chain past its limit is a cycle.</summary>
    internal System.Threading.AsyncLocal<int> Resolving { get; } = new();

    /// <summary>The values this flow is writing into templates — one reached again while it is written (a
    /// variable holding a template that names it) is a cycle.</summary>
    internal System.Threading.AsyncLocal<System.Collections.Immutable.ImmutableHashSet<object>?> Rendering { get; } = new();

    /// <summary>True when a frame of this flow was pushed for <paramref name="call"/> and its runner supplied
    /// <paramref name="name"/> — the supplied value wins over the call's own row.</summary>
    public bool Supplies(global::app.goal.step.action.@this call, string name)
    {
        for (var frame = _context.call.Current; frame != null; frame = frame.Caller)
            if (frame.Supplies(call, name)) return true;
        return false;
    }

    [JsonIgnore]
    internal actor.context.@this Context => _context;

    // The memory a name its frames and this memory hold nothing for is read from: a task's context, whose calls
    // continue its caller's (its root frame's caller is the frame its caller was in), reads its caller's, live. None
    // for every other memory.
    private @this? Outer => _context.call.Root?.Caller != null ? _context.Parent?.Variable : null;

    /// <summary>A memory born in its context, the one it belongs to.</summary>
    public @this(actor.context.@this context)
    {
        _context = context;
        _system = new system.@this();
    }

    // The system's variables, under this memory's own: what a name nothing else holds reads last.
    private readonly system.@this _system;

    /// <summary>
    /// Stores a Data under its own Data.Name.
    /// Convenience wrapper — the name comes from value.Name.
    /// </summary>
    public System.Threading.Tasks.ValueTask<data.@this> Set(data.@this value) => Set(value.Name, value);

    /// <summary>
    /// Stores a value under the given name and returns the stored Data.
    /// Semantics by `value` type:
    ///  - `data.@this` → stored under `name` as it is (no clone, no rename). The dictionary
    ///    key is the source of truth for lookups; `Data.Name` stays advisory — whatever the
    ///    producing handler set it to. Same object is reachable under both keys. One whose value
    ///    holds variables is stored as a copy of what it settles to, named `name`.
    ///  - non-Data → wrapped in a new `Data` named `name`.
    /// The Data the name held before is never changed: who still holds it reads what it held.
    /// <paramref name="name"/> is a variable's root; a write deeper in is the variable's own.
    /// </summary>
    public async System.Threading.Tasks.ValueTask<data.@this> Set(string name, object? value)
    {
        // A value that holds variables binds as it is now (data.Settle): a template renders here, at the set — a
        // name it can't read fails the set — and a reference (%x%) binds the referenced VALUE, not the marker
        // (data.Settle: the value INSTANCE is shared, so it stays lazy; the Properties bag is its own,
        // so a later `%y%!prop` write never bleeds onto x). y captures x's CURRENT value, not its future
        // reassignments. Storing the marker verbatim would go stale (!data rebinds every action) and a
        // self-assign (`set %a% = %a%`) would cycle on the value door. The reference resolves with the
        // context of the Data that carries it (a goal-call argument `place=%city%` reads the CALLER's
        // memory, whichever store it lands in). What binds takes the name `name` — a variable holding a
        // failure binds that failure; a reference to nothing (settled to no value) leaves `name` unset,
        // keeping nothing of the reference, so setting the missing one later doesn't reach it.
        if (value is data.@this reference && reference.HasVariable)
        {
            var bound = await reference.Settle();
            if (!bound.IsInitialized && !bound.Success) value = _context.NotFound(name);
            // the name binds the value under its own name, carrying what the Data carries (its properties, its
            // signature): a value never changes, so a write through either name makes a new value there and never
            // reaches the other
            else value = bound.Copy(name);
        }
        // what the value becomes where the name's value was (a task keeps the task written before it)
        if (value is data.@this carrier)
            value = await carrier.Replace(async () => (await Get(name)).Peek());

        // The name is a variable's root; a write deeper in is the variable's own (variable.Set).

        // What is bound before the set answers first: a refusal or a cancel is the answer, nothing written.
        var variable = Named(name);
        if (await Before("set", variable, name, value) is { } refused) return refused;

        var (stored, changed, before) = Bind(name, value);
        return changed ? await After(variable, name, before, stored) : stored;
    }

    // Binds `name` to `value`: the Data stored, whether the name changed (the same Data set again doesn't),
    // and what it held before (null when it was new).
    private (data.@this Stored, bool Changed, object? Before) Bind(string name, object? value)
    {
        // what the name read before, for the history: what the landing place holds, else what its frame reads beyond it
        var (frame, held) = Landing(name);
        var before = held ?? (frame != null && frame.TryGet(name, out var inherited) ? inherited : null);
        if (value is data.@this same && ReferenceEquals(before, same)) return (same, false, null);

        // A Data is stored as it is (it keeps the context it was born with, and its properties are its own); any other
        // value is a new Data. Never the binding changed in place: a Data a name held may be held elsewhere too (a step's
        // result under its name and %!data%, a row a list holds), and a write there would reach them.
        var stored = value as data.@this ?? new data.@this(name, value, context: _context);
        if (frame != null) frame.Set(name, stored);
        else Rows[name] = stored;
        return (stored, true, before?.Peek());
    }

    // Where a write to `name` lands, and what it holds there of its own: inside a call, the frame that keeps the name (a
    // loop's %item%, a call's parameter, a frame with memory of its own), else this context's memory (frame null); the
    // Data held there, null when it holds none — a name it reads from beyond is not its own.
    private (global::app.call.@this? Frame, data.@this? Held) Landing(string name)
    {
        var frame = _context.call.Current?.Keeper(name);
        if (frame != null) return (frame, frame.Holds(name) && frame.TryGet(name, out var framed) ? framed : null);
        return (null, _variables.TryGetValue(name, out var row) ? row : null);
    }

    // The variable type — once the app has it: the actors' stores are born before the app's types.
    private global::app.type.@this? type => _context.App.variable?.type;

    // The variable named `name`, as a set or a remove asks the actor's events with it and its events are handed it — made
    // from its bare name at once (no reading hop by hop); none before the app has its types.
    private global::app.type.item.variable.@this? Named(string name)
        => type is null ? null : new parser.@this(name, _context.App.type.list).Whole;

    // The moments a set or a remove of `variable` runs for this memory's actor, as its events answer for it.
    private async System.Threading.Tasks.ValueTask<global::app.@event.on.@this?> Moments(global::app.type.item.variable.@this? variable)
        => _context.Actor is not { } actor || variable is null ? null : await actor.@event.Moments(variable, _context.CancellationToken);

    // What is bound before `variable` changes to `value` (the moment `moment`): null to go on — nothing bound, or nothing
    // refused — else a failure or a Handled answer, which is the write's answer; a load of the actor's events that fails
    // is too.
    private async System.Threading.Tasks.ValueTask<data.@this?> Before(string moment, global::app.type.item.variable.@this? variable,
        string name, object? value)
    {
        global::app.@event.on.@this? moments;
        try { moments = await Moments(variable); }
        catch (global::app.error.AppException ex) { return _context.Error(ex.Error); }
        catch (System.OperationCanceledException) { return _context.Error(global::app.error.GoalError.Cancelled(_context)); }
        if (moments?[moment] is not { before.Count: > 0 } on) return null;
        var answer = await on.before.Start(variable!, _context, value as data.@this ?? new data.@this(name, value, context: _context));
        return answer is { Success: false } or { Handled: true } ? answer : null;
    }

    // `name` changed from `before` (null: it was new) to `stored`: the call stack records it for its history, then
    // what is bound after the set starts on the stored Data — its answer is the set's.
    private async System.Threading.Tasks.ValueTask<data.@this> After(global::app.type.item.variable.@this? variable, string name,
        object? before, data.@this stored)
    {
        _context.call.Record(this, name, before);
        return (await Moments(variable))?.set is { after.Count: > 0 } set ? await set.after.Start(variable!, stored, _context) : stored;
    }

    /// <summary>How many times a write is made again on a newer value written in between. Of many writers at once one lands
    /// each time, so the last of them loses as often as there are others; a write lost this often is undone by the
    /// program itself (<see cref="Undone"/>).</summary>
    internal const int Tries = 1_000;

    /// <summary>The answer of a write on <paramref name="name"/> lost <see cref="Tries"/> times: something bound before
    /// its set changes it each time.</summary>
    internal data.@this Undone(string name) => _context.Error(new global::app.error.@this(
        $"'{name}' was changed each of the {Tries} times it was about to be written: an event on its set undoes the write",
        "WriteUndone", 409));

    /// <summary>What <paramref name="name"/> holds — or, when it holds nothing or a null, the value
    /// <paramref name="value"/> gives birth to, stored under it in one step: runs asking at once all answer
    /// the same Data, never each a value of their own. A null's birth takes its place (<see cref="Replace"/>). A name
    /// plang answers itself is refused (<see cref="Refused"/>). A birth that is refused or answered otherwise is the
    /// answer, nothing stored. A name a call's frame keeps follows <see cref="Set(string, object?)"/>'s rules. What it
    /// answers is held where a write to the name lands (<see cref="Landed"/>).</summary>
    public async System.Threading.Tasks.ValueTask<data.@this> Ensure(string name,
        System.Func<System.Threading.Tasks.ValueTask<data.@this>> value)
    {
        if (await Refused(name) is { } unwritable) return unwritable;
        data.@this? born = null;
        for (var at = 0; at < Tries; at++)
        {
            var existing = Landed(name);
            if (existing.IsInitialized && !existing.Peek().IsNull) return existing;

            born ??= await value();
            if (!born.Success || born.Handled) return born;
            var item = born.Peek();
            if (existing.IsInitialized)
            {
                var answer = await Replace(name, existing, new data.@this(name, item, context: _context));
                if (!answer.Success || answer.Handled || !answer.Peek().IsNull) return answer;
                // the null was set again or removed in between: the same value is born on what the name holds now
                continue;
            }
            if (Landing(name).Frame != null) return await Set(name, item);

            var variable = Named(name);
            if (await Before("set", variable, name, item) is { } refused) return refused;
            data.@this? stored = null;
            var binding = Rows.GetOrAdd(name, _ => stored = new data.@this(name, item, context: _context));
            return ReferenceEquals(binding, stored) ? await After(variable, name, null, binding) : binding;
        }
        return Undone(name);
    }

    /// <summary>What <paramref name="name"/> holds where a write to it lands (the frame that keeps it, else this memory):
    /// a value read from beyond that — a frame with memory of its own (a task's run) reading what its caller holds — is
    /// bound there first, in a Data of its own over the same value, so a write on it never reaches the caller. A null, or
    /// nothing, is as it is found: there is no value to write into, and nothing is stored for it.</summary>
    internal data.@this Landed(string name)
    {
        var (frame, held) = Landing(name);
        if (Find(name) is not { } found) return _context.NotFound(name);
        if (held != null || !found.IsInitialized || found.Peek().IsNull) return found;
        var landed = found.Copy(_context);
        if (frame == null) return Rows.GetOrAdd(name, landed);
        frame.Set(name, landed);
        return landed;
    }

    /// <summary>Why nothing can be written into what <paramref name="name"/> holds: plang answers the name itself
    /// (<c>%Now%</c>, <c>%Identity%</c>), anew at each read, so there is nothing of the program's to change. Null for a
    /// name the program set, or can.</summary>
    internal async System.Threading.Tasks.ValueTask<data.@this?> Refused(string name)
    {
        if (Find(name) != null || _system.Ask(name, _context) is not { } asked) return null;
        var data = await asked;
        return data.Success ? Unwritable(name, data) : data;
    }

    /// <summary>The refusal of a write into <paramref name="data"/>, what plang answers for <paramref name="name"/>.</summary>
    internal data.@this Unwritable(string name, data.@this data) => _context.Error(new global::app.error.@this(
        $"'{name}' is plang's own and {(data.Peek().IsNull ? "holds nothing here" : "can't be written into")}",
        "VariableNotWritable", 400));

    /// <summary>Stores what <paramref name="data"/> holds under <paramref name="name"/> only if the name still
    /// holds <paramref name="expected"/> — the Data the caller read, unset when it held nothing — in one step; a newer
    /// value set in between is left alone, and is the answer. When <paramref name="expected"/> already holds the
    /// value there is nothing to write. What is bound before the set refusing or cancelling it is the answer;
    /// so is what is bound after it. The new binding carries what <paramref name="expected"/> carried (its
    /// properties), and the signatures on <paramref name="data"/>: none when what they were over was changed, and those there
    /// were when the write was only about the value. What is bound before runs for a
    /// write that can still lose: one that loses while it runs, made again, runs it again; what is bound after runs once,
    /// for the write that lands.</summary>
    public async System.Threading.Tasks.ValueTask<data.@this> Replace(string name, data.@this expected, data.@this data)
    {
        if (ReferenceEquals(expected.Peek(), data.Peek())) return expected;

        // the frame a write lands in reads what it holds outward — a frame with memory of its own (a task's run) reading
        // its caller's — and the write lands in it: the caller's stays as it was
        // (what it holds there, else what it reads beyond, is what the read must still be). A newer value is the answer
        // before anything bound on the set runs for a write that can't land.
        var (frame, held) = Landing(name);
        var read = held ?? Find(name);
        if (IsNewer()) return read ?? expected;
        var variable = Named(name);
        if (await Before("set", variable, name, data.Peek()) is { } refused) return refused;
        (frame, held) = Landing(name);
        read = held ?? Find(name);
        if (IsNewer()) return read ?? expected;

        // Rebind over what it held: its properties kept, the value new.
        var rebound = expected.Copy(name);
        rebound.SetValue(data.Peek());
        rebound.Signature = data.Signature;
        // it is the same variable, so it keeps what the binding carries: a property written there meanwhile is on this one
        // too. What was read beyond where the write lands (a task's caller's) is another variable's: its copy, as above
        if (held != null) rebound.Attachment = expected.Attachment;
        if (frame != null) frame.Set(name, rebound);
        else if (held != null ? !Rows.TryUpdate(name, rebound, expected) : !Rows.TryAdd(name, rebound)) return await Get(name);
        return await After(variable, name, expected.IsInitialized ? expected.Peek() : null, rebound);

        // the name holds something else than what was read; nothing is still nothing
        bool IsNewer() => read == null ? expected.IsInitialized : !ReferenceEquals(read, expected);
    }


    /// <summary>
    /// Diagnostic sync lookup — the in-memory Data a name holds, no async navigation. For
    /// `--debug` displays that must run on a sync surface (event handlers, formatters). Returns
    /// null when absent. Content reads still go through the async <see cref="Get"/> door; this is
    /// the in-memory rung only.
    /// </summary>
    public data.@this? Peek(string name) => string.IsNullOrEmpty(name) ? null : Find(name);

    // What a name holds: the frames of this context's calls first, inner first; then this memory's own, then its outer
    // memory's (a task's caller's); null when none. A system variable is never held, so never found here.
    private data.@this? Find(string name)
    {
        if (_context.call.Current is { } frame && frame.TryGet(name, out var framed)) return framed;
        return _variables.TryGetValue(name, out var row) ? row : Outer?.Find(name);
    }

    /// <summary>The value-counterpart to <see cref="Get"/>: hand back the VALUE a
    /// name holds, opened through its own door. The binding carries its own context,
    /// so a reference stored under another scope resolves there (goal-call by-value).</summary>
    public async System.Threading.Tasks.ValueTask<global::app.type.item.@this> Value(string name)
        => await (await Get(name)).Value();

    /// <summary>What <paramref name="name"/> holds — a variable's root; a variable reaches deeper
    /// through its own code. The frames of this context's calls win, inner first, over its memory; a task's reads
    /// fall through to its caller's. A system variable (<c>%Now%</c>, <c>%MyIdentity%</c>, …) answers last, in this
    /// memory's context, a new Data at each read. NotFound when nothing is bound.</summary>
    public async System.Threading.Tasks.ValueTask<data.@this> Get(string name)
    {
        if (string.IsNullOrEmpty(name)) return _context.NotFound(name ?? "");
        return Find(name) ?? await Builtin(name);
    }

    // What plang answers for `name`, one of its own (%Now%, %MyIdentity%), in this memory's context; NotFound for any other.
    private async System.Threading.Tasks.ValueTask<data.@this> Builtin(string name)
        => _system.Ask(name, _context) is { } asked ? await asked : _context.NotFound(name);

    /// <summary>
    /// Typed ask on the variable store — returns <c>Data&lt;T&gt;</c>. Identity hop:
    /// if the variable already holds a <typeparamref name="T"/>, its OWN Data is
    /// returned (aliasing/shared-sample/narrowing preserved). Otherwise the value
    /// is converted via <c>T.Create</c> into a NEW <c>Data&lt;T&gt;</c> — the stored
    /// variable is never rebound. Absent → Uninitialized; a decline carries its
    /// error. The typed door the parameter binder and goal-call mapping ask through.
    /// </summary>
    public async System.Threading.Tasks.ValueTask<data.@this<T>> Get<T>(string name)
        where T : global::app.type.item.@this, global::app.type.item.ICreate<T>
    {
        var existing = await Get(name);
        // Get never returns null and hands back a context-ful NotFound on a miss — return
        // its typed view (a value-less Data<T> with context intact), don't synthesize a
        // context-less Uninitialized.
        if (!existing.IsInitialized)
            return existing.As<T>();
        if (existing is data.@this<T> already) return already;          // identity hop
        var item = await existing.Value<T>();                          // T.Create(await Value(), existing)
        if (item == null) return data.@this<T>.From(existing);         // decline carries the error
        return _context.Ok<T>(item);
    }

    /// <summary>
    /// Whether <paramref name="name"/> is there, whatever it holds: the chain <see cref="Peek"/> reads, or a name plang
    /// answers itself (<c>%Now%</c>, <c>%!app%</c>). Nothing is read to say it.
    /// </summary>
    public bool Contains(string name)
    {
        // one a frame removed holds nothing, and hides the one beyond it
        if (_context.call.Current is { } frame && frame.TryGet(name, out var framed))
            return framed.IsInitialized || framed.IsUnsent;
        return _variables.ContainsKey(name) || _system.Name.Contains(name, Comparer) || (Outer?.Contains(name) ?? false);
    }

    /// <summary>
    /// Removes a variable from where a write to it lands (the frame that keeps it, else this memory), through the
    /// variable type's <c>on.remove</c>: what is bound before it is handed the value the name holds, and a refusal or a
    /// cancel is the answer, the variable left; what is bound after it is handed the value removed. Removed from a frame,
    /// the name isn't there for the rest of that frame's run, and what its caller holds by it stays. Answers the value
    /// removed, NotFound when the name held nothing.
    /// </summary>
    public async System.Threading.Tasks.ValueTask<data.@this> Remove(string name)
    {
        var (frame, held) = Landing(name);
        var removed = frame == null ? held : Find(name);
        if (removed == null || frame != null && !Contains(name)) return _context.NotFound(name);
        var variable = Named(name);
        if (await Before("remove", variable, name, removed) is { } refused) return refused;
        // nothing, held by the frame: a read stops there and never goes on to the caller's
        if (frame != null) frame.Set(name, _context.NotFound(name));
        else if (!Rows.TryRemove(name, out removed)) return _context.NotFound(name);
        return (await Moments(variable))?.remove is { after.Count: > 0 } remove
            ? await remove.after.Start(variable!, removed, _context) : removed;
    }

    /// <summary>The variables this memory holds, as a list — <c>%!app.variable.list%</c>: one variable per
    /// name, the current call's first (they shadow the actor's), a setting (<c>!</c>) left out. Born on
    /// each read; the memory itself is the one store.</summary>
    public global::app.type.item.list.@this<global::app.type.item.variable.@this> list
    {
        get
        {
            // the current call's, then this memory's own, then the system's under it
            var names = (_context.call.Current?.Names ?? []).Concat(_variables.Keys).Concat(_system.Name)
                .Where(n => !IsSystem(n) && Contains(n))
                .Distinct(StringComparer.OrdinalIgnoreCase);
            // a name the parser doesn't read back whole (stored by C#, not written in plang) isn't
            // one a program can name
            var variables = names.Select(name => new parser.@this(name, _context.App.type.list).Whole)
                .OfType<global::app.type.item.@this>();
            return new global::app.type.item.list.@this<global::app.type.item.variable.@this>(variables,
                _context.App.type.list[typeof(global::app.type.item.list.@this<global::app.type.item.variable.@this>)]);
        }
    }

    /// <summary>
    /// Clears all non-system variables.
    /// </summary>
    public void Clear()
    {
        var toRemove = _variables
            .Where(kvp => !IsSystem(kvp.Key))
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var key in toRemove)
        {
            Rows.TryRemove(key, out _);
        }
    }

    /// <summary>
    /// Captures user-visible variables for failure diagnostics (e.g. assertion errors).
    /// Excludes the infrastructure rows (!-prefixed, e.g. !data, !event); the system variables (Now, GUID, !app) live
    /// apart from the rows, so they are never among them. Each variable rides whole — its Data (name, type, value), held by reference — keyed by its
    /// name, so <c>%!error.Variables.foo%</c> navigates to it. Called when an error happens (assert,
    /// and every recorded error under --debug). ConcurrentDictionary enumeration is snapshot-style
    /// and safe during concurrent writes.
    /// </summary>
    public global::app.type.item.dict.@this Snapshot()
    {
        var vars = new global::app.type.item.dict.@this(_context.App.type.list[typeof(global::app.type.item.dict.@this)]);
        foreach (var kvp in _variables)
        {
            if (IsSystem(kvp.Key)) continue;
            vars = vars.Set(kvp.Key, kvp.Value);
        }
        return vars;
    }
}
