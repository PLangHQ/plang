namespace app.goal.step.action.keep;

/// <summary>
/// A keep — <c>variable.set</c> (its handler is an <see cref="global::app.module.IKeep"/>): it keeps a value in a
/// variable. When the step's other actions produce a value (<c>set %x% = %x% + 1</c> → <c>math.add</c>), that
/// value is what it keeps, so it follows them with <c>Value=%!data%</c>; when none does (<c>set %x% = 5, write
/// out %x%</c>), it stays where it stands.
/// </summary>
[global::app.Attributes.PlangType("keep")]
public class @this : global::app.goal.step.action.@this
{
    /// <summary>A keep IS a distinct plang type (the role is the type): its wire shape is action's.</summary>
    public @this(global::app.type.list.@this types) : base(types, types[typeof(@this)]) { }

    /// <summary>A keep holds its step's answer when it keeps what the actions before it produce (<c>Value=%!data%</c>,
    /// a <c>write to</c>); one with a value of its own (<c>set %seen% = %item%</c>) does not.</summary>
    internal override bool IsAnswer => Property["Value"]?.Value?.ToString() == Answer;

    // the Value a keep of its step's answer is written with, by Prefill and by the line
    private const string Answer = "%!data%";

    /// <summary>A keep of its step's answer belongs to the action whose value it keeps, so what follows it — a clause
    /// (<c>math.add(…); variable.set(Value=%!data%); on.error(…)</c>) — belongs there too: the clause binds to the action
    /// that fails, wherever the keep was written. A keep of a value of its own is a step action itself, and so is one
    /// after a condition, which gives it no answer to keep: a branch taken ends the chain before it.</summary>
    internal override bool Belongs(global::app.goal.step.action.@this? before) => IsAnswer && before is { IsCondition: false };

    /// <summary>A keep updates the action before it when it keeps that action's answer in the action's own
    /// <c>[Input]</c>: <c>list.query(List=%people%); variable.set(Name=%people%, Value=%!data%)</c> is the sorted
    /// <c>%people%</c>, built from <c>sort %people%</c> or from its <c>write to %people%</c>.</summary>
    internal override bool Updates(global::app.goal.step.action.@this? before)
        => IsAnswer && before?.Module[before.Name]?.Input is { } input
           && before[input.Name]?.Value is { HasVariable: true } value
           && string.Equals(value.ToString()?.Trim().Trim('%'), this["Name"]?.Value?.ToString()?.Trim().Trim('%'), System.StringComparison.OrdinalIgnoreCase);

    /// <summary>A program action of this keep's kind, in <paramref name="step"/>.</summary>
    internal override global::app.goal.step.action.@this Program(global::app.goal.step.@this? step)
        => new @this(Module.App.type.list) { Module = Module, Name = Name, Step = step };

    /// <summary>A keep takes its place once the line knows whether a value is produced: after the producers,
    /// keeping their value, or where it stands.</summary>
    internal override void Prefill(global::app.goal.step.pick.line.@this line, string call)
        => line.Keep(call, KeptValue.Replace(call, "Value=" + Answer, 1));

    // the starting line's Value slot — the name alone, before a comma or the closing parenthesis
    private static readonly System.Text.RegularExpressions.Regex KeptValue = new(@"\bValue(?=[,)])");
}
