namespace app.type.item.variable;

/// <summary>
/// A variable: its <see cref="Text"/> as written (<c>%user.address[idx].city%</c>) and its
/// <see cref="Code"/>, the hops that reach what it names — like a step's text and code. It is a
/// value, so its door is <see cref="Value"/>, which starts its code; the same variable writes
/// (<see cref="Set"/>). A property that names where to write (<c>variable.set</c>'s <c>Name</c>,
/// every <c>Data&lt;variable&gt;</c> slot) holds one.
/// <para><see cref="parser.@this">The parser</see> is the only thing that makes one from text.
/// <see cref="IName"/> tells the source generator's <c>Data&lt;T&gt;</c> emit a slot names a
/// variable rather than carrying a value.</para>
/// </summary>
[global::app.Attributes.PlangType("variable")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>, IName,
    global::app.type.item.IMatch<@this>, global::app.type.item.ILoad<@this>,
    global::app.type.item.IList<@this, global::app.type.item.list.@this<@this>>
{

    /// <summary>A key names this variable by its name; case is not the program's to get right.</summary>
    public System.Threading.Tasks.ValueTask<@this?> Match(string key)
        => System.Threading.Tasks.ValueTask.FromResult(string.Equals(Name, key, System.StringComparison.OrdinalIgnoreCase) ? this : null);

    /// <summary>The variable a key names — <c>%!app.variable["count"]%</c> is the variable <c>count</c>, whether or not it
    /// holds anything yet (a variable is a name; its value reads "not set" until a set), so a program binds on a
    /// variable before its first set. Any other value names none.</summary>
    public static System.Threading.Tasks.ValueTask<global::app.data.@this<@this>?> Select(global::app.type.item.@this key,
        global::app.actor.context.@this asker)
        => System.Threading.Tasks.ValueTask.FromResult(key is global::app.type.item.text.@this name
            && new parser.@this(name.ToString(), asker.App.type.list).Whole is { } variable
                ? asker.Ok<@this>(variable) : null);

    /// <summary>The variables belong to an actor, not to the app: there is no app-wide list of them.</summary>
    public static global::app.type.item.list.@this<@this> List(global::app.@this app)
        => throw new System.InvalidOperationException("a variable list belongs to an actor: use context.Variable");

    /// <summary>The variables the asker sees — its actor's memory.</summary>
    public static global::app.type.item.list.@this<@this>? Of(global::app.actor.context.@this context)
        => context.Variable.list;

    /// <summary>The variable as written, with its % signs.</summary>
    [Out] public string Text { get; }

    /// <summary>The hops that reach what the variable names, the root first.</summary>
    public code.@this Code { get; }

    internal @this(string text, code.@this code, global::app.type.@this type) : base(type)
    {
        Text = text;
        Code = code;
    }

    /// <summary>A bare name — <c>%x%</c> — not a setting (<c>%!x%</c>) and not a way into one
    /// (<c>%x.y%</c>).</summary>
    internal bool IsBare => Code.Count == 1 && !Code.Root.Name.StartsWith('!');

    /// <summary>One of the program's own variables: no <c>!</c> name and no binding on the way, its index and
    /// method values own too (<c>%user.items[i].name.replace("a", "b")%</c>). Content read from outside holds
    /// only these.</summary>
    internal bool IsProgram => Code.IsProgram;

    /// <summary>A value reached by members only — <c>%x%</c>, <c>%user.name%</c>.</summary>
    internal bool IsMembers => !Code.Root.Name.StartsWith('!')
        && Code.Items().Skip(1).All(h => h is code.Property { IsBinding: false });

    /// <summary>Reads one of the app's by its key — <c>%!app.goal["/show"]%</c>, <c>%!app.module["file"]%</c>: the
    /// app, a concept, then an index.</summary>
    internal bool IsKeyed => Code.Count > 2
        && string.Equals(Code.Root.Name, "!app", System.StringComparison.OrdinalIgnoreCase)
        && Code.Items().ElementAt(1) is code.Property { IsBinding: false }
        && Code.Items().ElementAt(2) is code.Index;

    /// <summary>The dotted paths a setting's variable spells, shortest first — <c>%!app.test.setting.parallel%</c>
    /// spells <c>app</c>, <c>app.test</c>, <c>app.test.setting</c>, <c>app.test.setting.parallel</c> (its root
    /// without the <c>!</c>, then each member). A binding, an index or a method ends them; a variable that is no
    /// setting's (<c>%x%</c>) spells none.</summary>
    internal IEnumerable<string> Paths
    {
        get
        {
            if (!Code.Root.Name.StartsWith('!')) yield break;
            var path = Code.Root.Name[1..];
            yield return path;
            foreach (var hop in Code.Items().Skip(1))
            {
                if (hop is not code.Property { IsBinding: false } member) yield break;
                path += "." + member.Name;
                yield return path;
            }
        }
    }

    /// <summary>The text between the % signs (<c>user.name</c>, <c>!data</c>) — the form the variable
    /// store takes while callers still hand it names.</summary>
    [global::app.LlmBuilder]
    public string Name => Text.Length >= 2 ? Text[1..^1] : Text;

    /// <summary>A variable is the name it reads (a variable object is made anew at every set): two that name the same are
    /// equal, as the memory compares names.</summary>
    public override bool Equals(object? obj)
        => obj is @this other && global::app.type.item.variable.list.@this.Comparer.Equals(Name, other.Name);

    public override int GetHashCode() => global::app.type.item.variable.list.@this.Comparer.GetHashCode(Name);

    /// <summary>Whether this variable names <paramref name="variable"/>: it is that one (as variables compare, by name),
    /// or it is a path (<c>%!app.variable["count"].on.set%</c>) whose hops, each only a lookup, reach that variable — the
    /// app's variables answering what their key selects. A path whose read runs something (<see cref="code.@this.Runs"/>)
    /// is never read to answer this.</summary>
    internal async System.Threading.Tasks.ValueTask<bool> Names(@this variable, global::app.actor.context.@this context)
    {
        if (Equals(variable)) return true;
        if (await Code.Runs(context)) return false;
        global::app.data.@this? at = null;
        foreach (var hop in Code.Items())
        {
            at = await hop.Start(at, context);
            if (!at.Success || !at.IsInitialized) return false;
            // the walk ends at the first variable it reaches, never read on into its moments (which load an actor's events)
            if (at.Peek() is @this reached) return reached.Equals(variable);
        }
        return false;
    }

    /// <summary>Why a step that reads this variable can't: it isn't there, or a variable written inside it (<c>[i]</c>, a
    /// method's value) isn't; null when each is. One of the program's, and an answer a run binds (<c>%!data%</c>), is
    /// there when the memory holds its name, whatever it holds: a field of it that is missing, or a method on it, is the
    /// action's to read, and nothing is read or called here. A name of plang's own is asked by its whole path — but one
    /// that calls a method or runs a goal is left to the action, so it happens once — and one that fails to read is the
    /// action's to answer.</summary>
    internal async System.Threading.Tasks.ValueTask<global::app.error.@this?> Missing(actor.context.@this context)
    {
        if (!Code.Root.IsApp && !context.Variable.Contains(Code.Root.Name))
            return new global::app.error.VariableNotFound(Code.Root.Name);
        for (code.Hop? hop = Code.Root; hop != null; hop = hop.Next)
            foreach (var variable in hop.Inside)
                if (await variable.Missing(context) is { } missing) return missing;
        if (!Code.Root.IsApp || await Code.Runs(context)) return null;
        return await Start(context) is { Success: true, IsInitialized: false, IsUnsent: false } ? await Unreached(context) : null;
    }

    /// <summary>Why this variable read to nothing: the hop that answered nothing and how far the ones before it reached,
    /// or the name itself when the memory has nothing under it. It is walked again to say it, up to the first hop that
    /// calls a method or runs a goal. For a write (<paramref name="isWrite"/>) the last hop is the one that isn't there,
    /// whatever a read of it answers.</summary>
    internal async System.Threading.Tasks.ValueTask<global::app.error.@this> Unreached(actor.context.@this context, bool isWrite = false)
    {
        global::app.data.@this? data = null;
        var reached = "";
        string? says = null;
        for (code.Hop? hop = Code.Root; hop != null && !await hop.Runs(context); hop = hop.Next)
        {
            var parent = data;
            data = isWrite && hop.Next == null ? context.NotFound(hop.Text) : await hop.Start(parent, context);
            if (!data.Success) return data.Error!;
            if (!data.IsInitialized && !data.IsUnsent)
            {
                if (parent == null) return new global::app.error.VariableNotFound(Code.Root.Name);
                var item = parent.Peek();
                var field = item.Type.Schema is { } schema
                    && (await schema.Open(item, new global::app.type.schema.make.@this(context))).Schema is { Property: { Count: > 0 } property } ? property : null;
                // null, or a dict or a list with nothing in it; a number 0 and a false hold something, and one whose
                // fields a schema says lacks this one, sent or not
                var empty = field == null && (item.IsNull || !item.IsLeaf && !item.IsTruthy());
                var isDict = await item.Is("dict", context);
                return new global::app.error.VariableNotFound(this, reached, empty ? null : item.Type.Schema?.Name ?? parent.Type.Name,
                    hop.Text.TrimStart('.'), new(item.IsNull || isDict, isDict && !item.IsNull, field != null ? says : null, isWrite), field);
            }
            reached += hop.Text;
            says = Says(data.Peek().Type, reached, says);
        }
        return new global::app.error.VariableNotFound(Name);
    }

    // What says the fields of a value of `type`, `reached` on the way: its file, or the one it is in; so is what a list is
    // of. `says` when it says none.
    private string? Says(global::app.type.@this type, string reached, string? says)
    {
        while (type is { Schema: null, Element: { } element }) type = element;
        return type.Schema == null ? says : type.Schema.Path?.ToString() ?? says ?? $"what %{reached}% is set as";
    }

    /// <summary>What the build's walk knows of this variable, by the type it knows its root by (<paramref name="scratch"/>):
    /// the type it leads to, with no value; or why a step can't read it, or write it (<paramref name="isWrite"/>), whatever
    /// it holds when the step runs, in the run's own words, since there is no such thing on the way or in a variable written
    /// inside it. Not there when it isn't known.</summary>
    internal global::app.data.@this Known(actor.context.@this scratch, bool isWrite = false)
    {
        foreach (var inside in Code.Items().SelectMany(hop => hop.Inside))
            if (inside.Known(scratch) is { Success: false } unknown) return unknown;
        if (!scratch.Variable.Contains(Code.Root.Name) || scratch.Variable.Peek(Code.Root.Name)?.Type is not { } type) return global::app.data.@this.NotFound(Text, scratch);
        var reached = Code.Root.Text;
        string? says = null;
        for (var hop = Code.Root.Next; hop != null; hop = hop.Next)
        {
            says = Says(type, reached, says);
            if (hop.Of(type) is not { } next)
                return scratch.Error(new global::app.error.VariableNotFound(this, reached, type.Schema!.Name ?? type.Name, hop.Text.TrimStart('.'),
                    new(Takes: true, IsDict: true, says, isWrite), type.Schema.Property));
            reached += hop.Text;
            type = next;
        }
        return type is { Polymorphic: true, Schema: null } ? global::app.data.@this.NotFound(Text, scratch)
            : new(Text, new @null.@this(type), type, context: scratch);
    }

    /// <summary>Runs the code: what the variable holds.</summary>
    public System.Threading.Tasks.ValueTask<global::app.data.@this> Start(actor.context.@this context)
        => Code.Start(context);

    /// <summary>Writes <paramref name="value"/> where the variable names: every hop but the last
    /// reaches the parent, and the last writes itself.</summary>
    public System.Threading.Tasks.ValueTask<global::app.data.@this> Set(object? value, actor.context.@this context)
        => Written(Code.Set(value, context), context);

    /// <summary>What the variable holds — or, when it holds nothing, the value <paramref name="value"/>
    /// gives birth to, written there (its code: a bare name in one step, a path read then written).</summary>
    public System.Threading.Tasks.ValueTask<global::app.data.@this> Ensure(
        System.Func<System.Threading.Tasks.ValueTask<global::app.data.@this>> value, actor.context.@this context)
        => Written(Code.Ensure(value, context), context);

    // What a write answered, failed with why when a value on the path has no such field. One that is done costs nothing.
    private System.Threading.Tasks.ValueTask<global::app.data.@this> Written(
        System.Threading.Tasks.ValueTask<global::app.data.@this> write, actor.context.@this context)
        => Code.Root.Next == null ? write : write.IsCompletedSuccessfully ? Written(write.Result, context) : Awaited(write, context);

    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Awaited(
        System.Threading.Tasks.ValueTask<global::app.data.@this> write, actor.context.@this context)
        => await Written(await write, context);

    private System.Threading.Tasks.ValueTask<global::app.data.@this> Written(global::app.data.@this written, actor.context.@this context)
        => !written.Success || written.Handled || written.IsInitialized ? new(written) : Refused(context);

    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Refused(actor.context.@this context)
        => context.Error(await Unreached(context, isWrite: true));

    // What the variable holds, its value touched (lazy content — a json list, a file's content — becomes what
    // it is), so a variable used as a list is its content; a failure or an ask is left as it is.
    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Content(global::app.data.@this data)
    {
        if (data.Success && !data.Exits) await data.Value();
        return data;
    }

    /// <summary>What the variable holds, as a <typeparamref name="TAs"/>, handed to <paramref name="then"/> —
    /// its content, touched. A variable that isn't there (<see cref="Missing"/>), a failure, an ask, or a value that
    /// isn't a TAs is the answer.</summary>
    public async System.Threading.Tasks.Task<global::app.data.@this> Use<TAs>(actor.context.@this context,
        System.Func<TAs, System.Threading.Tasks.Task<global::app.data.@this>> then)
        => await Missing(context) is { } missing ? context.Error(missing)
            : await (await Content(await Found(await Start(context), context))).Use(then);

    /// <summary>What the variable holds, as a <typeparamref name="TAs"/>, handed to <paramref name="then"/>, which
    /// answers it changed — a new value, written back (<see cref="Replace"/>), so what is bound on the set runs AFTER
    /// the change is made: a refusal there is the answer; or a program's structure changed in place, which the holder
    /// holds already, so nothing is written back. A newer value written in between is changed in its turn, so no change is
    /// lost — but one undone each time is refused (<see cref="list.@this.Undone"/>). A variable that isn't there
    /// (<see cref="Missing"/>), a failure, an ask, or a value that isn't a TAs is the answer, nothing changed.</summary>
    public async System.Threading.Tasks.Task<global::app.data.@this> Change<TAs>(actor.context.@this context,
        System.Func<TAs, System.Threading.Tasks.Task<global::app.data.@this>> then) where TAs : global::app.type.item.@this
    {
        if (await Missing(context) is { } missing) return context.Error(missing);
        for (var at = 0; at < list.@this.Tries; at++)
        {
            // the root's binding read once and the variable read from it, so what is changed and what the change is
            // written over are of one moment
            var held = await Code.Root.Start(null, context);
            var data = await Content(await Found(await Code.Root.Read(held, context), context));
            var newer = false;
            var answer = await data.Use<TAs>(async value =>
            {
                // a change the value refuses where it has no answer to carry it (a second row under a key) is the answer
                global::app.data.@this changed;
                try { changed = await then(value); }
                catch (global::app.error.AppException refused) { return context.Error(refused.Error); }
                if (!changed.Success)
                {
                    foreach (var hop in Code.Items().Skip(1).Reverse()) changed = await hop.Placed(changed, context);
                    return changed;
                }
                if (changed.Exits) return changed;
                // the change answers the new value (a program's structure answers itself, changed in place), and the
                // variable is written to hold it in a binding of its own: the Data read still holds what it held
                var next = await changed.Value();
                // a program's structure changed in place is the one the holder holds already: nothing to write back
                if (ReferenceEquals(next, value)) return changed;
                var written = await Replace(held, next, context);
                // the variable held a newer value than the one changed, so this change didn't land: the change is made
                // again on what it holds then, however many landed in between
                newer = written.Success && !written.Handled && !ReferenceEquals(written.Peek(), next);
                return written.Success && !written.Handled ? changed : written;
            });
            if (!newer) return answer;
        }
        return context.Variable.Undone(Code.Root.Name);
    }

    /// <summary>Writes <paramref name="value"/> only if the variable's root still holds <paramref name="expected"/> —
    /// the binding the caller read the variable from — and answers what the variable holds then: the value written,
    /// else the newer one, left alone; what is bound on the root's set answers too.</summary>
    public System.Threading.Tasks.ValueTask<global::app.data.@this> Replace(global::app.data.@this expected,
        global::app.type.item.@this value, actor.context.@this context)
        => Code.Replace(expected, value, context);

    /// <summary>What the variable holds, through that value's own door (a container deep-renders, a
    /// template renders, a scalar answers itself) — the one read a value holding just this variable (a text, a
    /// source) answers with. The asker's answer: a variable that holds nothing is VariableNotFound, a read that
    /// answered an error is that error, each on <paramref name="data"/> with nothing held — never a success holding
    /// nothing. A chain of
    /// references deeper than the memory allows is a cycle: the crash net for this door. Unreachable today —
    /// a set stores what a reference names, never the reference (data.Settle), so no stored chain exists — kept
    /// so a future binding that stores a reference fails as a plang error instead of overflowing the stack.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.type.item.@this> Value(global::app.data.@this data)
    {
        var resolving = data.Context.Variable.Resolving;
        if (resolving.Value++ > 50)
        {
            resolving.Value = 0;
            throw new global::app.error.AppException($"variable resolve cycle on '{Text}'", "VarResolveCycle", 400);
        }
        try
        {
            var resolved = await Found(await Start(data.Context), data.Context);
            // a use never writes a failure on the holder: the binding is read through a Data of its own, so a read that
            // fails (a file gone) fails this use and the variable reads again at its next; a read that succeeds is the
            // binding's, what it came with and the value it narrowed to (data.Carry)
            if (resolved.IsInitialized && resolved.Success)
            {
                var use = resolved.Copy(data.Context);
                var value = await use.Value();
                if (use.Success)
                {
                    resolved.Carry(use);
                    return value;
                }
                resolved = use;
            }
            if (resolved.IsUnsent && resolved.Success) return resolved.Peek();
            data.Fail(resolved.Error!);
            return data.Empty;
        }
        finally { resolving.Value--; }
    }

    /// <summary>
    /// The typed ask (<see cref="global::app.type.item.ICreate{TSelf}"/>): pass-through. A variable
    /// NAMES a thing — it is born from its text at the wire boundary, never converted from a value.
    /// Anything but a variable is a decline.
    /// </summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        if (raw is @this v) return v;
        data.Fail(new global::app.error.@this(
            $"%{data.Name}% holds a {(raw as global::app.type.item.@this)?.Type.Name ?? raw?.GetType().Name} — a variable names a thing; it is born typed (declare 'type:variable'), never created from a value.",
            "CreateVariableDeclined", 400));
        return null;
    }

    /// <summary>The name at a string-expecting boundary (<c>Variables.Get(name.Value)</c>).</summary>
    public static implicit operator string(@this v) => v.Name;

    /// <summary>
    /// variable's family <c>Convert</c> hook: the text a value holds, read as a variable
    /// (<see cref="parser.@this.Whole"/>); text that isn't one is a decline with the parser's reason.
    /// </summary>
    public static global::app.data.@this Convert(object? value, string? kind, actor.context.@this context)
    {
        var raw = value as string
            ?? (value as global::app.type.item.@this)?.Clr<string>()
            ?? value?.ToString() ?? "";
        var parser = new parser.@this(raw, context.App.type.list);
        return parser.Whole is { } born ? context.Ok(born) : context.Error(parser.Error[0]);
    }

    /// <summary>The raw-name callsites (<c>Data.As&lt;T&gt;</c>, the type's <c>Create</c> and
    /// <c>Read</c>, the variable reader) — throw boundaries: the variable <paramref name="raw"/> writes,
    /// or the parser's reason thrown. A <c>.pr</c> row's list (<paramref name="given"/>) already holds
    /// it, parsed at build.</summary>
    public static @this Resolve(string raw, actor.context.@this context, IReadOnlyList<@this>? given = null)
    {
        // a row's list holds it already — as written (%x%) or as its bare name (x)
        if (given?.FirstOrDefault(v => v.Text == raw || v.Name == raw) is { } variable) return variable;
        var parser = new parser.@this(raw, context.App.type.list);
        return parser.Whole ?? throw new global::app.error.AppException(parser.Error[0].Message, "InvalidVariable", 400);
    }

    /// <summary>A variable born from its text, for direct C# composition (tests, App.Run):
    /// <c>new variable("myList", types)</c> names <c>%myList%</c>, born holding <paramref name="types"/>' variable.</summary>
    public @this(string name, global::app.type.list.@this types) : this(new parser.@this(name, types).Whole
                                     ?? throw new System.ArgumentException($"'{name}' is not a variable name.", nameof(name))) { }

    private @this(@this variable) : this(variable.Text, variable.Code, variable.Type) { }

    public override string ToString() => Name;

    /// <summary>A variable is a leaf that NAMES a slot — its wire form is its text, which the
    /// parser reads back into the same variable.</summary>
    public override bool IsLeaf => true;

    /// <summary>A variable IS a reference (it resolves to what the binding holds): a Data holding one is followed to the
    /// Data it names (<c>data.Follow</c>), and settles to a copy of it (<c>data.Settle</c>).</summary>
    public override bool IsVariable => true;

    /// <summary>A variable holds itself.</summary>
    public override IReadOnlyList<@this> Variable => [this];

    /// <summary>What the variable holds, for a step that uses it. One that isn't there answers no value, failed with why;
    /// a field that wasn't sent is there, empty. Whether it is there at all is asked with <see cref="Start"/>.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this?> Get(actor.context.@this ctx)
        => await Found(await Start(ctx), ctx);

    // `data`, what this variable read to, failed with why when it isn't there. One whose value stands for another Data
    // (an action's options, read whole) is that Data; a variable held as a value is itself. One that is there costs
    // nothing.
    private System.Threading.Tasks.ValueTask<global::app.data.@this> Found(global::app.data.@this data, actor.context.@this context)
    {
        if (!data.Success) return new(data);
        if (!data.IsInitialized && !data.IsUnsent) return Failed(data, context);
        if (data.IsVariable) return new(data);
        var whole = data.Item!.Get(data.Context);
        return whole.IsCompletedSuccessfully ? new(whole.Result ?? data) : Whole(whole, data);
    }

    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Whole(
        System.Threading.Tasks.ValueTask<global::app.data.@this?> whole, global::app.data.@this data) => await whole ?? data;

    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Failed(global::app.data.@this data, actor.context.@this context)
    {
        var missing = context.NotFound(data.Name);
        missing.Fail(await Unreached(context));
        return missing;
    }

    /// <summary>One variable navigated as itself (<c>%!app.variable.user.name%</c>): its members, and its
    /// <c>type</c> — the type of what it holds.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
    {
        if (!string.Equals(key, "type", System.StringComparison.OrdinalIgnoreCase))
            return await base.Get(parent, key);
        var data = await Start(parent.Context);
        return data.IsInitialized ? new global::app.data.@this(key, data.Type, parent: parent) : data;
    }

    /// <summary>A reference renders itself FRESH every read — like a computed, never memoized onto
    /// the holding Data. The same authored reference (a goal-call param <c>planStep=%item%</c>) is
    /// reused across calls; caching one call's resolved value onto it would freeze every later call
    /// on the first binding.</summary>
    public override bool Cacheable => false;

    /// <summary>A variable writes itself as the variable it names; the writer shows it.</summary>
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter w) { w.Variable(Name); return default; }
}
