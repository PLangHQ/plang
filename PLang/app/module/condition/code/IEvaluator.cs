using System.Threading.Tasks;
using app.module.code;
using Operator = global::app.data.Operator;

namespace app.module.condition.code;

// Evaluation is async: an operand may be IBooleanResolvable (a path), whose
// truthiness is resolved with I/O.
public interface IEvaluator : ICode
{
    /// <summary>What <paramref name="op"/> answers of the two sides, a plang bool or the error; Left's own truth when it
    /// is left out.</summary>
    Task<data.@this<global::app.type.item.@bool.@this>> Evaluate(data.@this<global::app.type.item.choice.@this<Operator>>? op,
        data.@this? left, data.@this? right, global::app.actor.context.@this context);

    /// <summary>Build-time: what's wrong with a condition's operands as written, or null.</summary>
    Task<global::app.error.@this?> Operands(data.@this<global::app.type.item.choice.@this<Operator>>? op, data.@this? right);
}
