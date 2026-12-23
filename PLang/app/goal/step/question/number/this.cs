namespace app.goal.step.question.number;

/// <summary>
/// Whether a step's words give a number its code writes and they don't write as digits — <c>RetryCount=1</c> on
/// <c>on error retry once</c>. The check that finds it reads no human language.
/// </summary>
/// <param name="Property">The property it is a value of.</param>
/// <param name="Value">The number, as the code writes it.</param>
public sealed record @this(int Step, string Action, string Property, string Value, string Text, string Code)
    : question.@this(Step, Action, Text, Code)
{
    public override Kind Kind => Kind.Number;

    /// <summary><c>s&lt;step&gt;_&lt;module.action&gt;.&lt;Property&gt;=&lt;value&gt;</c>.</summary>
    public override string Id => $"s{Step}_{Action}.{Property}={Value}";

    public override string Message => $"your answer writes {Value}, which the step doesn't — leave out what the step doesn't give";

    protected override string Key => "UnwrittenNumber";

    protected override bool Stands(global::app.type.item.number.@this yes) => yes >= (global::app.type.item.number.@this)0.5;
}
