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
        return IsApp && member.IsInitialized ? member : context.NotFound(name);
    }

    /// <summary>Whether the name names something a program can read — a name the program sets is its own, always; a
    /// <c>!</c> name is one a run binds (an action's answer <c>%!data%</c>), a shortcut, whether or not it has an answer
    /// here (<c>%!error%</c> with no error in play), else what <see cref="Start"/> would read: a binding, the app's
    /// member, a module. <c>%!photo.png%</c> names none of them.</summary>
    internal async System.Threading.Tasks.ValueTask<bool> Names(global::app.actor.context.@this context)
        => !IsApp || await Runs(context) || (await Start(null, context)).IsInitialized;

    /// <summary>Whether reading the name runs a goal of plang's: a <c>!</c> name the memory doesn't bind that is a
    /// shortcut (<c>%!goal%</c>). The app's member, a module or a binding is read, nothing run.</summary>
    internal async System.Threading.Tasks.ValueTask<bool> Runs(global::app.actor.context.@this context)
        => Name.StartsWith('!') && !(await context.Variable.Get(Name)).IsInitialized
           && await context.App.shortcut.Get(Name[1..], context) is { Success: true };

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
        for (var hop = Next; hop != null && data.Success && data.IsInitialized; hop = hop.Next)
        {
            if (IsApp && data.Peek().IsNull) return data;
            data = await hop.Start(data, context);
        }
        return data;
    }

    /// <summary>Writes <paramref name="value"/> onto <paramref name="parent"/>, a binding of the write's own: the value
    /// itself at the root, else through the steps after it, a parent that holds nothing made an empty dict first when the
    /// write goes into it. With none, the variable rebinds to the value, or — with steps after it — the next writes on
    /// the root's binding (an app's member takes the write where it stands).</summary>
    internal override async System.Threading.Tasks.ValueTask<global::app.data.@this> Write(
        global::app.data.@this? parent, object? value, global::app.actor.context.@this context, bool binding = false)
    {
        if (parent is null)
            return Next is null
                ? await Set(null, value, context)
                : await Next.Write(await Binding(context), value, context, binding: true);
        if (Next is not null)
        {
            if (IsBirth(parent)) parent.SetValue((await Empty(context)).Peek());
            return await Next.Write(parent, value, context, binding: true);
        }
        parent.SetValue(value);
        return parent;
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

    /// <summary>The binding a write further in starts from. One of the program's: what the name holds where a write to it
    /// lands, nothing stored when it holds nothing (the write makes the dict, <see cref="IsBirth"/>, and stores it whole).
    /// A <c>!</c> name takes the write where it stands: the app's or a module
    /// (<c>%!http.request.setting.timeout%</c>), else an empty dict stored under it.</summary>
    internal async System.Threading.Tasks.ValueTask<global::app.data.@this> Binding(global::app.actor.context.@this context)
    {
        if (!Next!.IsInto) return await Start(null, context);
        if (IsProgram) return context.Variable.Landed(Name);
        if (await Start(null, context) is { IsInitialized: true } data) return data;
        return await context.Variable.Ensure(Name, () => Empty(context));
    }
}
