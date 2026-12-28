namespace app.Attributes;

/// <summary>
/// This action is a calculation: it changes nothing and only answers (<c>math.divide</c>, <c>list.count</c>), so one whose
/// answer nothing uses does nothing, and the build refuses the step with it. An action asked for its failure
/// (<c>signing.verify</c>), or whose answer the build writes back (<c>list.query</c>), is none. A <c>[Question]</c> is one
/// already. The builder asks the action (<c>action.IsCalculation</c>), never the handler.
/// </summary>
[System.AttributeUsage(System.AttributeTargets.Class, Inherited = false)]
public sealed class CalculationAttribute : System.Attribute
{
}
