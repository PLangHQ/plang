namespace app.goal.step.action.loop;

/// <summary>
/// A loop — <c>loop.foreach</c> (its handler is an <see cref="global::app.module.ILoop"/>): it runs the actions
/// after it in its step for each item, so it leads the step's code. It answers that in the code the build knows
/// before the LLM does (<see cref="Know"/>) and in the formal line pick pre-fills (<see cref="Prefill"/>).
/// </summary>
[global::app.Attributes.PlangType("loop")]
public class @this : global::app.goal.step.action.@this
{
    /// <summary>A loop IS a distinct plang type (the role is the type): its wire shape is action's.</summary>
    public @this(global::app.type.list.@this types) : base(types, types[typeof(@this)]) { }

    /// <summary>A program action of this loop's kind, in <paramref name="step"/>.</summary>
    internal override global::app.goal.step.action.@this Program(global::app.goal.step.@this? step)
        => new @this(Module.App.type.list) { Module = Module, Name = Name, Step = step };

    /// <summary>What it runs for each item, as the chain it stands in — a step's, a condition's body, a recovery — says
    /// the first time it is asked: at the loop's first run, when a build has put in the last of the chain's
    /// actions.</summary>
    internal override global::app.goal.step.action.list.@this? Body => _body ??= _code?.Body(this);
    private global::app.goal.step.action.list.@this? _body;
    private global::app.goal.step.action.list.@this? _code;

    /// <summary>Takes <paramref name="code"/>, the chain it stands in.</summary>
    internal override void Attach(global::app.goal.step.action.@this? before, global::app.goal.step.action.list.@this code)
    {
        _code = code;
        _body = null;
    }

    /// <summary>What follows a loop runs once for each item, so perhaps never.</summary>
    internal override bool IsGate => true;

    /// <summary>A loop leads the pre-filled line: what follows it is what it runs.</summary>
    internal override void Prefill(global::app.goal.step.pick.line.@this line, global::app.goal.step.pick.list.@this pick, string call) => line.Lead(call);

    /// <summary>A loop leads the known code, over the step's first variable; with none it isn't known.</summary>
    internal override Task Know(global::app.goal.step.pick.line.@this line, global::app.goal.step.pick.list.@this pick, actor.context.@this context)
    {
        if (pick.First() is { } collection) line.Lead($"{Module.Name}.{Name}(Collection={collection.Text})");
        return Task.CompletedTask;
    }
}
