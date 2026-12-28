namespace app.goal.step.question.text;

/// <summary>
/// Whether a step's words give a text its code writes and they don't hold — <c>Key="NotFound"</c> on <c>ignore if not
/// found</c> — in a property a step may give in other words (<c>property.IsImplied</c>). The check that finds it reads no
/// human language.
/// </summary>
/// <param name="Property">The property it is the value of.</param>
/// <param name="Value">The text, as the code means it.</param>
public sealed record @this(int Step, string Action, string Property, string Value, string Text, string Code)
    : question.@this(Step, Action, Text, Code)
{
    public override Kind Kind => Kind.Text;

    /// <summary><c>s&lt;step&gt;_&lt;module.action&gt;.&lt;Property&gt;=&lt;value&gt;</c>.</summary>
    public override string Id => $"s{Step}_{Action}.{Property}={Value}";

    public override string Message => $"your answer writes \"{Value}\", which the step doesn't — leave out what the step doesn't give";

    protected override string Key => "UnwrittenText";

    protected override bool Stands(global::app.type.item.number.@this yes) => yes >= (global::app.type.item.number.@this)0.5;
}
