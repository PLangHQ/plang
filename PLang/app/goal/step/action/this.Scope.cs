namespace app.goal.step.action;

// The action at the build's walk over a scratch store (goal.step.list.Scope): it runs nothing.
public partial class @this
{
    /// <summary>This action at the build's walk. Its handler is bound to <paramref name="scratch"/> and
    /// checks its variable properties against what the store knows (<c>IClass.Check</c>); then an
    /// <c>IScope</c> handler makes its own change to the store, and any other action leaves its
    /// return's empty value as <c>%!data%</c> (a typed null for a text, and where the type has no empty value). An action
    /// that runs what the walk doesn't go into (<see cref="IsCaller"/>) leaves no variable known. The
    /// steps of its branch body are walked in place, each keeping what it knows. One error per
    /// property the store says is the wrong type or isn't there, and the <c>IScope</c>'s own; a handler that doesn't bind
    /// is left to Build. It is in the action's frame, as its run is, so a file it names is found from its goal's
    /// folder.</summary>
    public async System.Threading.Tasks.Task<System.Collections.Generic.List<global::app.error.@this>> Scope(
        global::app.actor.context.@this scratch)
    {
        await using var call = Frame(scratch.call, await scratch.call.Setting(), scratch.Variable);
        var declined = new System.Collections.Generic.List<global::app.error.@this>();
        var (handler, bindError) = await Bind(scratch);
        if (bindError == null && handler is global::app.module.IClass @class)
            declined.AddRange(await @class.Check());
        if (IsCaller) scratch.Variable.Clear();
        if (bindError == null && handler is global::app.module.IScope scope)
        {
            if (await scope.Scope() is { } refused) declined.Add(refused);
        }
        else
        {
            var types = scratch.App.type.list;
            var returned = Return ?? types["item"];
            // an empty text says nothing of the one it answers, which may be a number's or a path's characters
            global::app.type.item.@this value = returned.Is(types["text"]) ? new global::app.type.item.@null.@this(returned) : returned.Empty(scratch);
            await scratch.Variable.Set("!data", new global::app.data.@this("!data", value, returned, context: scratch));
        }
        if (Child.Count == 0) return declined;

        var body = new body.@this(scratch);
        for (int i = 0; i < Child.Count; i++)
            declined.AddRange(await Child[i].Scope(scratch));
        await body.Leave();
        return declined;
    }

    /// <summary>Whether this action decides if what follows it in its step runs, or how often: a condition does, and a
    /// loop.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    internal virtual bool IsGate => IsCondition;
}
