namespace app.goal.step.question.variable;

/// <summary>
/// Whether a step's words change the variable its code writes, when the code keeps in it what the step calculates —
/// <c>divide %price% by 2</c> does, <c>add %price% and %tax%</c> doesn't. The two codes look the same; only the sentence
/// tells.
/// </summary>
/// <param name="Variable">The variable the set writes, as the step writes it: <c>%price%</c>.</param>
public sealed record @this(int Step, string Variable, string Text, string Code)
    : question.@this(Step, "variable.set", Text, Code)
{
    public override Kind Kind => Kind.Variable;

    /// <summary><c>s&lt;step&gt;_variable.set.Name=&lt;name&gt;</c>.</summary>
    public override string Id => $"s{Step}_{Action}.Name={Variable.Trim('%')}";

    public override string Message => $"your answer changes {Variable}, which the step only reads — never set a variable the step only reads";

    protected override string Key => "ReadVariableSet";

    protected override bool Stands(global::app.type.item.number.@this yes) => yes >= (global::app.type.item.number.@this)0.5;
}
