using System.Threading.Tasks;
using app.error;
using Operator = global::app.data.Operator;

namespace app.module.condition.code;

public sealed class Default : IEvaluator
{
    public string Name => "default";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    // A property left out is born uninitialized; a written Right=null is initialized, holding null.
    // A condition with no Operator is Left's own truth (Operator.Truth) — the value answers for itself (a
    // path: does it exist). A Left that failed, or whose variable names nothing, is its error.

    public async Task<data.@this<global::app.type.item.@bool.@this>> Evaluate(
        data.@this<global::app.type.item.choice.@this<Operator>>? op, data.@this? left, data.@this? right,
        global::app.actor.context.@this context)
    {
        if (op is not { IsInitialized: true }) return await Operator.Truth(left, context);
        return data.@this<global::app.type.item.@bool.@this>.From(await op.Use(async choice =>
        {
            Operator @operator = choice!;
            // The operator answers a plang bool — true, false, or the developer's error. An operand whose
            // variable names nothing is that error (VariableNotFound), whichever operator asks. A field a
            // schema has that wasn't sent is null.
            try { return await @operator.Evaluate(left, right, context); }
            catch (Exception ex) when (ex is ArgumentException or OverflowException or InvalidCastException)
            {
                return EvaluationError(context, left, @operator, right, ex);
            }
        }));
    }

    public async Task<global::app.error.@this?> Operands(data.@this<global::app.type.item.choice.@this<Operator>>? op, data.@this? right)
    {
        var hasRight = right is { IsInitialized: true };
        if (op is not { IsInitialized: true })
            return !hasRight ? null : new ValidationError(
                "Right is compared by an Operator — write the Operator, or leave Right out for Left's own truth", "OperandExtra");
        if (op.HasVariable) return null;   // an operator named by a variable is known at run
        Operator @operator = (await op.Value())!;
        return @operator.Operands(hasRight);
    }

    private static data.@this<global::app.type.item.@bool.@this> EvaluationError(global::app.actor.context.@this ctx, data.@this? left, Operator op, data.@this? right, Exception ex)
    {
        var leftType = left?.Peek()?.Type.Name ?? "null";
        var rightType = right?.Peek()?.Type.Name ?? "null";

        return ctx.Error<global::app.type.item.@bool.@this>(new ValidationError(
            $"Condition evaluation failed: '{left?.Peek()}' ({leftType}) {op.Value} '{right?.Peek()}' ({rightType}) — {ex.Message}",
            "EvaluationError")
        {
            Exception = ex,
            FixSuggestion = $"Valid operators: {string.Join(", ", Operator.Choices(null))}"
        });
    }
}
