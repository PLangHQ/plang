namespace app.type.item.variable.code;

/// <summary>
/// The root: the name the value lives under in memory (<c>user</c>, <c>!app</c>, <c>!data</c>).
/// </summary>
public sealed class Variable : Hop
{
    public string Name { get; }

    internal Variable(string name, Hop? next, global::app.type.@this type) : base(name, next, type) => Name = name;

    public override string Kind => "variable";

    /// <summary>A name the program sets is its own; a <c>!</c> name (<c>%!app%</c>, <c>%!trace%</c>) is the
    /// app's or a binding's.</summary>
    internal override bool IsProgram => !Name.StartsWith('!');

    protected override System.Threading.Tasks.ValueTask Piece(global::app.type.format.IWriter writer) { writer.String(Name); return default; }

    /// <summary>What the name holds. A <c>!</c> name the memory doesn't bind is the app's shortcut by that name
    /// (<c>%!goal%</c>: what its goal answers for this asker), else the app's member (<c>%!build%</c> while
    /// building), else the module by that name (<c>%!llm%</c>); a member that holds nothing and is no module's name
    /// is null (<c>%!test%</c> with no test running). The bindings (<c>!app</c>, <c>!data</c>, …) answer first.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Start(
        global::app.data.@this? previous, global::app.actor.context.@this context)
    {
        var bound = await context.Variable.Get(Name);
        if (bound.IsInitialized || !Name.StartsWith('!')) return bound;
        var name = Name[1..];
        if (await context.App.shortcut.Get(name, context) is { Success: true } data && await data.Value() is { } shortcut)
            return await shortcut.Read(context);
        var app = await context.Variable.Get("!app");
        var member = await app.Peek().Get(app, name);
        if (member.IsInitialized && !member.Peek().IsNull) return member;
        var module = await context.App.module.Get(name, context);
        if (module.Success) return new global::app.data.@this(name, await module.Value(), context: context);
        return IsApp && member.IsInitialized ? member : context.NotFound(Name);
    }

    /// <summary>Whether the name names something a program can read — a name the program sets is its own, always; a
    /// <c>!</c> name is one a run binds (an action's answer <c>%!data%</c>), a shortcut, whether or not it has an answer
    /// here (<c>%!error%</c> with no error in play), else what <see cref="Start"/> would read: a binding, the app's
    /// member, a module. <c>%!photo.png%</c> names none of them.</summary>
    internal async System.Threading.Tasks.ValueTask<bool> Names(global::app.actor.context.@this context)
        => !IsApp || await Runs(context) || (await Start(null, context)).IsInitialized;

    /// <summary>Whether reading the name runs a goal of plang's: a <c>!</c> name the memory doesn't bind that is a
    /// shortcut (<c>%!goal%</c>). The app's member, a module or a binding is read, nothing run.</summary>
    internal override async System.Threading.Tasks.ValueTask<bool> Runs(global::app.actor.context.@this context)
        => Name.StartsWith('!') && !(await context.Variable.Get(Name)).IsInitialized
           && await context.App.shortcut.Get(Name[1..], context) is { Success: true };

    /// <summary>Whether a write further in lands where the name's value stands, rather than on a binding made again: a
    /// <c>!</c> name the memory holds a value under (<c>%!data%</c>), or one plang answers itself — a shortcut, whether or
    /// not it has an answer, the app or a module. Any other name is the program's to write. A shortcut's goal isn't run to
    /// say it.</summary>
    internal async System.Threading.Tasks.ValueTask<bool> Stands(global::app.actor.context.@this context)
    {
        if (IsProgram) return false;
        if (context.Variable.Peek(Name) is { } held) return !held.Success || !held.Peek().IsNull;
        return await Runs(context) || await Start(null, context) is { Success: false } or { IsInitialized: true };
    }

    // the ! names a run binds as it goes — never there before it runs
    private static readonly string[] Bound = ["!data", "!buildData"];

    /// <summary>A name of plang's own (<c>%!app%</c>, <c>%!error%</c>): a <c>!</c> name that is no answer a run binds.
    /// plang knows every path under it.</summary>
    internal bool IsApp => !IsProgram && !Bound.Contains(Name, global::app.type.item.variable.list.@this.Comparer);

    /// <summary>What the name holds — <paramref name="previous"/> when handed one, the binding read at a moment the
    /// asker keeps — then the steps after it, the first of them stepping on that binding. A step that fails or reaches
    /// nothing answers there; on a name of plang's own a member of null is null (<c>%!error.message%</c> with no error
    /// in play).</summary>
    internal override async System.Threading.Tasks.ValueTask<global::app.data.@this> Read(
        global::app.data.@this? previous, global::app.actor.context.@this context)
    {
        var data = previous ?? await Start(null, context);
        for (var hop = Next; hop != null && data.Success && (data.IsInitialized || data.IsUnsent); hop = hop.Next)
        {
            if (IsApp && data.Peek().IsNull) return data;
            data = await hop.Start(data, context);
        }
        return data;
    }

    /// <summary>Writes <paramref name="value"/> onto <paramref name="parent"/>, a binding of the write's own: the value
    /// itself at the root, else through the steps after it, a parent that holds nothing made an empty dict first when the
    /// write goes into it. With none, the variable rebinds to the value, or — with steps after it — the write lands where
    /// the name's value stands (<see cref="Stands"/>).</summary>
    internal override async System.Threading.Tasks.ValueTask<global::app.data.@this> Write(global::app.data.@this? parent, object? value,
        global::app.actor.context.@this context, bool binding = false, Asked asked = Asked.All)
    {
        if (parent is null) return Next is null ? await Set(null, value, context) : await Land(value, context);
        if (Next is not null)
        {
            if (IsBirth(parent)) parent.SetValue((await Empty(context)).Peek());
            return await Next.Write(parent, value, context, binding: true, asked);
        }
        parent.SetValue(value);
        return parent;
    }

    // A write that lands where the name's value stands (Stands): on the memory's own Data, or on what plang answers (a
    // module's setting, a member the app takes). What plang answers is this read's alone, so nothing is kept on it: a
    // member its value has no place for is the value's refusal, and a write into a value that isn't there, or onto its
    // binding, is refused as one into %Now% is.
    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Land(object? value, global::app.actor.context.@this context)
    {
        var data = await Start(null, context);
        if (!data.Success) return data;
        if (ReferenceEquals(context.Variable.Peek(Name), data))
        {
            var opened = await Opened(data, context);
            return opened.Success ? await Next!.Write(opened, value, context, binding: true) : opened;
        }
        if (!data.IsInitialized || data.Peek().IsNull || !Next!.IsInto) return context.Variable.Unwritable(Name, data);
        return await Next.Write(data, value, context);
    }

    /// <summary>Whether a write further in makes <paramref name="held"/>, the root's binding, a dict: it goes into the
    /// value, and there is none.</summary>
    internal bool IsBirth(global::app.data.@this held) => Next!.IsInto && (!held.IsInitialized || held.Peek().IsNull);

    // what a root that holds nothing becomes, for a write further in
    private System.Threading.Tasks.ValueTask<global::app.data.@this> Empty(global::app.actor.context.@this context)
        => context.App.type.list["dict"].Create(new System.Collections.Generic.Dictionary<string, object?>(), context);

    /// <summary>The variable rebinds to <paramref name="value"/>.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Set(
        global::app.data.@this? parent, object? value, global::app.actor.context.@this context)
        => await context.Variable.Set(Name, value);

    /// <summary>The binding a write further in starts from, for a binding made again (not <see cref="Stands"/>): what
    /// the name holds where a write to it lands, nothing stored when it holds nothing (the write makes the dict,
    /// <see cref="IsBirth"/>, and stores it whole). Content nobody has read is opened first.</summary>
    internal System.Threading.Tasks.ValueTask<global::app.data.@this> Binding(global::app.actor.context.@this context)
        => Next!.IsInto ? Opened(context.Variable.Landed(Name), context) : Opened(context);

    // what the name holds, for a write onto the binding itself
    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Opened(global::app.actor.context.@this context)
        => await Opened(await Start(null, context), context);

    // `data` with its content read, as any use reads it: what came with it (its signature, its properties) is on it
    // before a write that changes it. A value already read answers itself.
    private System.Threading.Tasks.ValueTask<global::app.data.@this> Opened(global::app.data.@this data,
        global::app.actor.context.@this context)
        => data.Success && data.Peek() is source or content.@this ? Open(data, data.Peek(), context) : new(data);

    // Read through a Data of its own, so a read that fails is the write's answer and the variable stays as it was.
    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Open(global::app.data.@this data,
        global::app.type.item.@this item, global::app.actor.context.@this context)
    {
        var read = data.Copy(context);
        // what it carries is one, whoever writes to it meanwhile
        read.Attachment = data.Carried;
        await read.Value();
        if (!read.Success) return read;
        // read by another meanwhile: what it holds now is newer than this read
        if (ReferenceEquals(data.Peek(), item)) data.Carry(read);
        return data;
    }
}
