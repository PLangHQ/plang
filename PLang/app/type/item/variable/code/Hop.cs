namespace app.type.item.variable.code;

/// <summary>
/// One step of a variable's <see cref="@this">code</see>: it gets the value the step before it
/// answered and does its one step — the way actions pass <c>%!data%</c>. Each kind reads its own
/// piece off the <see cref="parser.@this">parser</see>, runs it, writes at it, and writes itself
/// into the <c>.pr</c> under its kind (<c>{"property": "address"}</c>).
/// </summary>
public abstract class Hop : global::app.type.item.@this, global::app.type.item.ICreate<Hop>
{
    /// <summary>The piece as written: <c>user</c>, <c>.address</c>, <c>[idx]</c>, <c>!cost</c>,
    /// <c>.replace("-", " ")</c>.</summary>
    public string Text { get; }

    /// <summary>The step after this one; null for the last.</summary>
    internal Hop? Next { get; }

    protected Hop(string text, Hop? next, global::app.type.@this type) : base(type)
    {
        Text = text;
        Next = next;
    }

    /// <summary>This step and every step after it, in order.</summary>
    internal IEnumerable<Hop> Chain => Next is null ? [this] : Next.Chain.Prepend(this);

    /// <summary>The kind the <c>.pr</c> writes it under: <c>variable</c>, <c>property</c>,
    /// <c>index</c>, <c>method</c>.</summary>
    public abstract string Kind { get; }

    /// <summary>Whether this step stays among the program's own variables — it names no <c>!</c> binding and
    /// reaches nothing but what the program set, and every value it is handed is its own too. Content read
    /// from outside holds only variables whose every step is.</summary>
    internal abstract bool IsProgram { get; }

    /// <summary>Whether reading this step only looks up what is there (a variable, a property, an index) — never a
    /// method's call, which may do something each time it is read.</summary>
    internal virtual bool IsLookup => true;

    /// <summary>The variables written inside this step: an index's key (<c>[i]</c>), a method's values
    /// (<c>.replace("a", %b%)</c>); most steps hold none.</summary>
    internal virtual IEnumerable<variable.@this> Inside => [];

    /// <summary>Whether reading this step runs something: a method, a goal of plang's (a shortcut), or one in a variable
    /// written inside it.</summary>
    internal virtual async System.Threading.Tasks.ValueTask<bool> Runs(global::app.actor.context.@this context)
    {
        if (!IsLookup) return true;
        foreach (var variable in Inside)
            if (await variable.Code.Runs(context)) return true;
        return false;
    }

    /// <summary>The type this step leads to on a value of <paramref name="type"/>, as far as that says: <c>item</c> when it
    /// may be anything, null when a value of it surely has no such thing. Nothing is read.</summary>
    internal virtual global::app.type.@this? Of(global::app.type.@this type) => Type.Types!["item"];

    /// <summary>What a value of <paramref name="type"/> has by <paramref name="name"/>: the field a schema says, else the
    /// value's own member (<c>count</c>), else what a dict of one type is of. Null when a schema names the fields and this is
    /// none of them, nor one that a part of it may have. A field that an option may say more of is <c>item</c>. On a list a
    /// number is a row, and any other name isn't known: it may be the list's own, or its first row's.</summary>
    private protected global::app.type.@this? Field(global::app.type.@this type, string name)
    {
        var any = Type.Types!["item"];
        if (type.kind is global::app.type.item.list.kind.element.@this)
            return int.TryParse(name, out _) ? Type.Types!.schema.Each(type) ?? any : any;
        var schema = type.Schema;
        if (schema?.IsOpen(name) == true) return any;
        // one that only a part names is, in a dict of one type, of that type too
        if (schema?.Of(name) is { } field) return type.Element == null || schema.Property[name] != null ? field : any;
        if (type.Property?[name] != null) return any;
        if (type.Element is { } element) return element;
        return schema is { IsAny: false } && schema.Naming(name, isField: false).Count == 0 ? null : any;
    }

    /// <summary>Its one step on <paramref name="previous"/> — the root has none.</summary>
    public abstract System.Threading.Tasks.ValueTask<global::app.data.@this> Start(
        global::app.data.@this? previous, global::app.actor.context.@this context);

    /// <summary>Writes <paramref name="value"/> at this step, on <paramref name="parent"/> — what the
    /// steps before it reached (the root has none). A step that can't be written answers the error.</summary>
    public virtual System.Threading.Tasks.ValueTask<global::app.data.@this> Set(
        global::app.data.@this? parent, object? value, global::app.actor.context.@this context)
        => System.Threading.Tasks.ValueTask.FromResult(context.Error(new global::app.error.@this(
            $"'{Text}' can't be written to — a {Kind} answers a value, it holds none.", "VariableNotWritable", 400)));

    /// <summary>What a value that says what is in it asks of what is written into it.</summary>
    internal enum Asked : byte
    {
        /// <summary>All that the type of the field or the row says: the step wrote it.</summary>
        All,

        /// <summary>Only that it is the type: it is empty, there for the next write to go into.</summary>
        Type,

        /// <summary>Nothing: it was asked where it was changed.</summary>
        Nothing,
    }

    /// <summary>Its write on <paramref name="parent"/>, knowing whether that is the variable's binding
    /// (<paramref name="binding"/>), and what is asked of the value. Most steps are the same either way.</summary>
    internal virtual System.Threading.Tasks.ValueTask<global::app.data.@this> Set(global::app.data.@this? parent, object? value,
        global::app.actor.context.@this context, bool binding, Asked asked) => Set(parent, value, context);

    // Writes `value` into what `parent` holds, at `key`.
    private protected System.Threading.Tasks.ValueTask<global::app.data.@this> Put(global::app.data.@this parent, string key, bool isIndex,
        object? value, global::app.actor.context.@this context, bool binding, Asked asked)
        => asked == Asked.Nothing || parent.Peek().Type.Takes((value as global::app.data.@this)?.Peek() ?? value as global::app.type.item.@this)
            ? parent.Set(key, isIndex, value, keeps: binding) : Check(parent, key, isIndex, value, context, binding, asked);

    private static async System.Threading.Tasks.ValueTask<global::app.data.@this> Check(global::app.data.@this parent, string key, bool isIndex,
        object? value, global::app.actor.context.@this context, bool binding, Asked asked)
    {
        var data = value as global::app.data.@this ?? new global::app.data.@this(key, value, context: context);
        // read, it may be one that is written as it is
        if (parent.Peek().Type.Takes(await data.Value())) return await parent.Set(key, isIndex, data, keeps: binding);
        var written = await new global::app.type.schema.make.@this(context).Write(parent, key, isIndex, data, asked == Asked.Type);
        if (written == null) return await parent.Set(key, isIndex, value, keeps: binding);
        // no such field: nothing is written, and the variable says why
        if (!written.Success || !written.IsInitialized) return written;
        parent.SetValue(written.Peek());
        return parent;
    }

    /// <summary>Where it stands in the value it steps on, as a problem says it (<c>address</c>, <c>[0]</c>).</summary>
    private protected virtual System.Threading.Tasks.ValueTask<string> Place(global::app.actor.context.@this context) => new(Text);

    /// <summary><paramref name="refused"/>, the answer of a write into what this step reaches, said from the value it steps
    /// on.</summary>
    internal async System.Threading.Tasks.ValueTask<global::app.data.@this> Placed(global::app.data.@this refused,
        global::app.actor.context.@this context)
        => refused.Error is global::app.error.ValidationError { validation: not null } error
            ? context.Error(error.At(await Place(context))) : refused;

    /// <summary>Its step, then the steps after it; a step that fails or reaches nothing answers there. The walk goes
    /// on into a field that wasn't sent, whose type says what is in it.</summary>
    internal virtual async System.Threading.Tasks.ValueTask<global::app.data.@this> Read(
        global::app.data.@this? previous, global::app.actor.context.@this context)
    {
        var data = await Start(previous, context);
        return Next is null || !data.Success || !data.IsInitialized && !data.IsUnsent ? data : await Next.Read(data, context);
    }

    /// <summary>The value in <paramref name="parent"/>'s slot at this step, for a write that goes further in. By default
    /// its read: a method's answer, a binding's Properties.</summary>
    internal virtual System.Threading.Tasks.ValueTask<global::app.data.@this> Slot(
        global::app.data.@this parent, global::app.actor.context.@this context) => Start(parent, context);

    /// <summary>Whether a write through this step, right after the root, goes into the value the root holds — a root that
    /// holds nothing becomes an empty dict for it — rather than onto the binding itself.</summary>
    internal virtual bool IsInto => true;

    /// <summary>Writes <paramref name="value"/>: the last step sets itself on <paramref name="parent"/>; any other step
    /// takes its slot in the parent and hands it to the next. A slot holding nothing leaves the write nowhere to land.
    /// Whether <paramref name="parent"/> is the variable's binding (<paramref name="binding"/>) is the root's to say, and
    /// what is asked of the value (<paramref name="asked"/>) is the writer's.</summary>
    internal virtual async System.Threading.Tasks.ValueTask<global::app.data.@this> Write(global::app.data.@this? parent, object? value,
        global::app.actor.context.@this context, bool binding = false, Asked asked = Asked.All)
    {
        if (parent is null) return Next is null ? await Set(parent, value, context, binding, asked) : context.NotFound(Text);
        var written = await Landed(parent, value, context, binding, asked);
        // a write that landed in parent, at this step or deeper, changed what its signatures are over — whether a level
        // repointed or the rebuild stopped in place below (a structure, a domain object, a bag)
        if (!written.Success) return written;
        if (parent.Signature != null) return await Changed(parent, written, context);
        parent.Changed();
        return written;
    }

    // What was `written` in parent, which is signed: its signatures go, unless the write is about a value they aren't over
    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Changed(global::app.data.@this parent, global::app.data.@this written,
        global::app.actor.context.@this context)
    {
        if (!await IsAbout(parent, context)) parent.Changed();
        return written;
    }

    // Whether a write from this step on is about a value (it goes through a `!` name) and under none of the signatures on
    // `parent`. One made for a row of plang's own store is over what is about its value too, and so is any when a value on
    // the way, or the one written on, is of a type written in a view of its own (a run).
    private System.Threading.Tasks.ValueTask<bool> IsAbout(global::app.data.@this parent, global::app.actor.context.@this context)
    {
        // most values are signed by nobody, and a write to one costs no walk
        if (parent.Signature is not { } signature || ReferenceEquals(signature.First.View, global::app.View.Store)
            || !Chain.Any(hop => hop is Property { IsBinding: true })) return new(false);
        return Walk(parent, context);

        async System.Threading.Tasks.ValueTask<bool> Walk(global::app.data.@this data, global::app.actor.context.@this context)
        {
            foreach (var hop in Chain)
            {
                if (data.Type?.View != null) return false;
                if (hop is Property { IsBinding: true }) break;
                data = await hop.Slot(data, context);
            }
            return true;
        }
    }

    // The write at this step (the last) or through it to the next. A value never changes: the write further in makes a
    // new one in the slot, which this step then writes into the parent, so each step up holds a new value too. What is
    // about the slot's value (a `!` name) is on the slot, which goes into the parent the same way. A node changed where it
    // stands (a program's structure, a domain object) is the same instance after the write, and the rebuild ends there.
    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Landed(global::app.data.@this parent, object? value,
        global::app.actor.context.@this context, bool binding, Asked asked)
    {
        if (Next is null) return await Set(parent, value, context, binding, asked);
        var found = await Slot(parent, context);
        if (found.IsUnsent) found = await Empty(found, context);
        if (!found.Success) return found;
        if (!found.IsInitialized)
            return context.Error(new global::app.error.@this(
                $"%{parent.Path}{Text}% holds nothing, so %{parent.Path}{string.Concat(Chain.Select(hop => hop.Text))}% has nowhere to be written",
                "VariableNotFound", 404));
        // the slot is a Data of the write's own: the parent's value hands its row's copy (a dict's, a list's), so the row
        // that value holds stays as it was
        var held = found.Peek();
        var written = await Next.Write(found, value, context, asked: asked);
        if (!written.Success) return await Placed(written, context);
        // a write that left the slot's value as it was wrote it where it stands (a domain object's member, a program's
        // structure): it ran once, there, and the rebuild ends
        if (ReferenceEquals(found.Peek(), held) && Next is not Property { IsBinding: true }) return written;
        var rebuilt = await (ReferenceEquals(found.Peek(), held) || parent.Signature != null
            ? About(parent, found, ReferenceEquals(found.Peek(), held), context, binding)
            : Set(parent, found, context, binding, Asked.Nothing));
        return rebuilt.Success ? written : rebuilt;
    }

    // The slot `found` put into parent when what is about its value changed (isSame: that alone), or parent is signed
    private async System.Threading.Tasks.ValueTask<global::app.data.@this> About(global::app.data.@this parent, global::app.data.@this found,
        bool isSame, global::app.actor.context.@this context, bool binding)
    {
        // what is about a value in a slot is kept by what holds rows of its own, and by no other
        if (isSame && (this is Property { IsBinding: true } || (await parent.Value()).Rows(context) == null)) return Nowhere(parent, context);
        // the same content, with what is about it: made beside the parent, which takes it as it takes a read's answer, so
        // who signed it stays
        var isAbout = await IsAbout(parent, context);
        var into = parent;
        if (isAbout)
        {
            into = parent.Copy(context);
            into.Attachment = parent.Attachment;
        }
        var rebuilt = await Set(into, found, context, binding, Asked.Nothing);
        if (!rebuilt.Success) return rebuilt;
        // one that keeps the value alone (a table's row, a program's structure)
        if (isSame && !(await Slot(into, context)).HasProperties) return Nowhere(parent, context);
        if (isAbout) parent.Carry(into);
        return rebuilt;
    }

    // What is about the value in this step's slot on `parent` can't be kept there.
    private global::app.data.@this Nowhere(global::app.data.@this parent, global::app.actor.context.@this context)
        => context.Error(new global::app.error.@this(
            $"%{parent.Path}{string.Concat(Chain.Select(hop => hop.Text))}% can't be written: %{parent.Path}% (a {parent.Type.Name}) has nowhere to keep what is about '{Text}'",
            "VariableNotWritable", 400));

    // What the field `unsent`, which wasn't sent, is for a write that goes into it.
    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Empty(global::app.data.@this unsent, global::app.actor.context.@this context)
    {
        var empty = await new global::app.type.schema.make.@this(context).Empty(unsent.Type);
        return empty.Success ? empty.Copy(unsent.Name) : await Placed(empty, context);
    }

    /// <summary>Its <c>.pr</c> form, in every view: one object under its kind — <c>{"property": "address"}</c>.</summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        writer.BeginObject();
        writer.Name(Kind);
        await Piece(writer);
        writer.EndObject();
    }

    /// <summary>What it writes under its kind.</summary>
    protected abstract System.Threading.Tasks.ValueTask Piece(global::app.type.format.IWriter writer);

    public override string ToString() => Text;
}
