namespace app.goal.step.question;

/// <summary>What a question asks about — how a template tells them apart.</summary>
public enum Kind
{
    /// <summary>A number the code writes (<see cref="number.@this"/>).</summary>
    Number,
    /// <summary>A text the code writes where a step may give it in other words (<see cref="text.@this"/>).</summary>
    Text,
    /// <summary>An action the code holds, uses or leaves out (<see cref="action.@this"/>).</summary>
    Action,
    /// <summary>A variable the code keeps the step's calculation in (<see cref="variable.@this"/>).</summary>
    Variable,
}

/// <summary>
/// What a step's code leaves for the decider to say, a yes/no under <see cref="Id"/>, before the code is taken or
/// refused: only the step's sentence tells, in whatever language it is written, and no check reads one. It holds
/// what it is about and what its answer means; a template writes the words it is asked in.
/// </summary>
/// <param name="Step">The step's index.</param>
/// <param name="Action">The action it is about, <c>module.action</c>.</param>
/// <param name="Text">The step as written.</param>
/// <param name="Code">The step's line in the answer, in formal.</param>
public abstract record @this(int Step, string Action, string Text, string Code)
{
    public abstract Kind Kind { get; }

    /// <summary>The id it is asked under, and its answer comes back under.</summary>
    public abstract string Id { get; }

    /// <summary>Why the code is refused when its answer refuses it.</summary>
    public abstract string Message { get; }

    /// <summary>The key of that refusal.</summary>
    protected abstract string Key { get; }

    /// <summary>Whether the code stands on the decider's <paramref name="yes"/>, its share of a yes.</summary>
    protected abstract bool Stands(global::app.type.item.number.@this yes);

    /// <summary>The refusal the decider's <paramref name="answer"/> means, or null when the code stands. One it holds
    /// no answer to is refused. An id holds dots, so its entry is found by its name, not navigated as a path.</summary>
    public async System.Threading.Tasks.Task<global::app.error.@this?> Refused(
        global::app.type.item.dict.@this answer, global::app.actor.context.@this context)
    {
        var entry = answer.Entries(context).FirstOrDefault(e => e.Name == Id);
        if (entry != null && await entry.Value() is global::app.type.item.dict.@this said
            && said.Get<global::app.type.item.number.@this>("noul", context) is { } yes && Stands(yes)) return null;
        return Error;
    }

    /// <summary>What its step says of it while the code isn't confirmed: unanswered, or refused by its answer.</summary>
    internal global::app.error.@this Error => new(Message, Key, 400);
}
