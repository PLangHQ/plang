namespace app.type.item.variable.code;

/// <summary>
/// A variable's code: its hops in order, the root first. Each hop gets what the one before it
/// answered and does its one step. Program structure — born with no context, shared by every run;
/// <see cref="Start"/> and <see cref="Set"/> take the asker's.
/// </summary>
public sealed class @this : global::app.type.item.list.bare.@this<Hop>
{
    /// <summary>The code <paramref name="first"/> starts: it and every step after it. Its <c>.pr</c> form is the hops
    /// in order, each under its kind.</summary>
    internal @this(Hop first, global::app.type.@this type) : base(first.Chain, type) { }

    /// <summary>The root: the name the value lives under in memory.</summary>
    public Variable Root => (Variable)this[0];

    /// <summary>Whether every hop stays among the program's own variables.</summary>
    internal bool IsProgram => Items().All(hop => hop.IsProgram);

    /// <summary>Whether reading it only looks up what is there: no step of it is a method's call.</summary>
    internal bool IsLookup => Items().All(hop => hop.IsLookup);

    /// <summary>Whether reading it runs something, so it is read once, by the action: a method, or a goal of plang's (a
    /// shortcut), in its own steps or in a variable written inside one.</summary>
    internal async System.Threading.Tasks.ValueTask<bool> Runs(global::app.actor.context.@this context)
    {
        for (Hop? hop = Root; hop != null; hop = hop.Next)
            if (await hop.Runs(context)) return true;
        return false;
    }

    /// <summary>Runs every hop: what the variable holds — or, for a path read from a value
    /// (<see cref="parser.@this.Path"/>, no root), what <paramref name="from"/> holds there.</summary>
    public System.Threading.Tasks.ValueTask<global::app.data.@this> Start(global::app.actor.context.@this context,
        global::app.data.@this? from = null)
        => this[0].Read(from, context);

    /// <summary>The root writes, and each step hands the write on to the next, the last writing itself: a member
    /// sets that member, an index that key, a <c>!</c> name the binding's Properties, a bare root
    /// rebinds the variable. A root that holds nothing or a null becomes an empty dict when a member or key is
    /// written into it; a <c>!</c> name written straight on the root needs the variable to exist. A node on
    /// the way that holds nothing leaves the write nowhere to land: an error naming that node, never a
    /// quiet success. A value that holds variables is written as it reads now, as a root's is (the store settles
    /// it): a template renders here, a reference writes what it names, a name it can't read fails the write. One written on
    /// a name of plang's own is judged first, as a send is: a secret inside what the step names stops it.</summary>
    public async System.Threading.Tasks.ValueTask<global::app.data.@this> Set(object? value, global::app.actor.context.@this context)
    {
        // a bare root sets its whole value in one step: there is nothing of another write's in it to lose
        if (CountRaw == 1) return await Root.Set(null, value, context);

        if (value is global::app.data.@this given)
        {
            var settled = Root.IsApp ? await Judged(given, context) : await given.Settle();
            if (!settled.Success) return settled;
            value = settled;
        }
        // what the value becomes where the variable's value was (a task keeps the task written before it)
        if (value is global::app.data.@this carrier)
            value = await carrier.Replace(async () => (await Start(context)).Peek());

        // what a `!` name holds, or plang answers for it, takes the write where it stands; a binding is made again on what it holds
        // until the write lands, or is lost once too often
        if (await Root.Stands(context)) return await Root.Write(null, value, context);
        if (await context.Variable.Refused(Root.Name) is { } refused) return refused;
        for (var at = 0; at < list.@this.Tries; at++)
        {
            var held = await Root.Binding(context);
            // a variable that holds a failure is the write's answer
            if (!held.Success) return held;
            var (answer, lost) = await Rebind(held, value, context, Hop.Asked.All);
            if (!lost) return answer;
        }
        return context.Variable.Undone(Root.Name);
    }

    // What the step writes on a name of plang's own, settled once and judged as a send is: what a setting holds goes out
    // with every request, or to every program, long after this step. A secret the step names is taken; one inside what it
    // names is the error, saying where it is. The value is read here too, so one that can't be read is the write's answer
    // and no setting is handed it.
    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Judged(global::app.data.@this given,
        global::app.actor.context.@this context)
    {
        try
        {
            var (judged, view) = await global::app.View.Send.Judge(given, context);
            await view.Look(judged.Peek(), context);
            await judged.Value();
            return judged;
        }
        catch (global::app.error.AppException stopped) { return context.Error(stopped.Error); }
    }

    // One write onto what the root held: the root's next value made on a Data of the write's own over `held` (a value
    // never changes, so only the levels on the variable's path are made new), set only if the root still holds `held`.
    // The answer is what the root holds then, lost when that is a newer value than `held`; a refused write, or one an
    // event answered, is the answer, never lost.
    // The one write that lands where it stands: one that left the root's value as it was (a domain object's member, a
    // program's structure, a member kept in the binding's properties) changed `held` itself. `held` is the store's own
    // binding, so a change to its properties is the store's, as a binding's properties and a program's structure are
    // written where they stand; there is no newer value for it to lose to. What the binding carries is one for every write
    // on it, so properties written at once all land.
    private async System.Threading.Tasks.ValueTask<(global::app.data.@this Answer, bool Lost)> Rebind(
        global::app.data.@this held, object? value, global::app.actor.context.@this context, Hop.Asked asked)
    {
        var carried = held.Carried;
        var next = held.Copy(context);
        next.Attachment = carried;
        var written = await Root.Write(next, value, context, asked: asked);
        // refused, or not there to be written: nothing changed
        if (!written.Success || written.Handled || !written.IsInitialized) return (written, false);
        if (ReferenceEquals(next.Peek(), held.Peek()))
        {
            // the binding's first property: it was put on `next` alone, so it is written again where it stands, on what
            // the binding carries, made here once for every write at once
            if (carried == null && (next.HasProperty || next.HasProperties))
            {
                _ = held.Attachment;
                return await Rebind(held, value, context, asked);
            }
            // the write ran once, where it stands: what the binding covers changed
            held.Changed();
            return (written, false);
        }
        var after = await context.Variable.Replace(Root.Name, held, next.Peek());
        return (after, after.Success && !after.Handled && !ReferenceEquals(after.Peek(), next.Peek()));
    }

    /// <summary>What the variable holds — or, when it holds nothing or a null, the value <paramref name="value"/> gives
    /// birth to, written there. A bare root does it in one step through memory (runs asking at once all answer the
    /// same Data); a path writes it only over the binding it was read from, and reads again when that is newer. What plang
    /// answers for a <c>!</c> name takes the write where it stands. A refused birth or write is the answer.</summary>
    public async System.Threading.Tasks.ValueTask<global::app.data.@this> Ensure(
        System.Func<System.Threading.Tasks.ValueTask<global::app.data.@this>> value, global::app.actor.context.@this context)
    {
        // a bare root is born in one step in memory, as Set sets it whole: there is no other write's change in it to lose
        if (CountRaw == 1) return await context.Variable.Ensure(Root.Name, value);
        if (Root.IsProgram && await context.Variable.Refused(Root.Name) is { } refused) return refused;
        var data = await Start(context);
        if (data.IsInitialized && !data.Peek().IsNull) return data;
        var born = await value();
        if (!born.Success || born.Handled) return born;
        if (await Root.Stands(context))
        {
            var set = await Set(born.Peek(), context);
            return set.Success && !set.Handled ? await Start(context) : set;
        }
        for (var at = 0; at < list.@this.Tries; at++)
        {
            var held = await Root.Binding(context);
            if (!held.Success) return held;
            // what another write bore there meanwhile is what the variable holds
            data = await Root.Read(held, context);
            if (data.IsInitialized && !data.Peek().IsNull) return data;
            // it is born for a change that comes next, which is asked then
            var (answer, lost) = await Rebind(held, born.Peek(), context, Hop.Asked.Type);
            if (lost) continue;
            return answer.Success && !answer.Handled ? await Start(context) : answer;
        }
        return context.Variable.Undone(Root.Name);
    }

    /// <summary>Writes <paramref name="value"/> only if the root still holds <paramref name="expected"/> — the binding the
    /// variable was read from — and answers what the variable holds then: the value written when it landed, else the
    /// newer one, left alone. A refused write, or one an event answered, is the answer as it is. What plang answers for a
    /// <c>!</c> name takes the write where it stands.</summary>
    public async System.Threading.Tasks.ValueTask<global::app.data.@this> Replace(global::app.data.@this expected,
        global::app.type.item.@this value, global::app.actor.context.@this context)
    {
        if (await Root.Stands(context))
        {
            // where it stands nothing newer can win: what landed is the value (the write itself answers its holder)
            var set = await Set(value, context);
            return !set.Success || set.Handled ? set : context.Ok(value);
        }
        // the change was asked of the value it was made on
        var (answer, _) = await Rebind(expected, value, context, Hop.Asked.Nothing);
        return !answer.Success || answer.Handled ? answer : await Root.Read(answer, context);
    }
}
