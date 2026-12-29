using app.module.assert.code;
using app.module.condition.code;
using Operator = global::app.data.Operator;

namespace app.module.assert;

[Action("compare")]
public partial class Compare : IContext
{
    public partial data.@this Left { get; init; }
    /// <summary>Left out: what is asserted is Left's own truth, as in an <c>if</c>.</summary>
    public partial data.@this<global::app.type.item.choice.@this<Operator>>? Operator { get; init; }
    public partial data.@this? Right { get; init; }
    public partial data.@this<global::app.type.item.text.@this>? Message { get; init; }

    [Code]
    public partial IAssert Assert { get; }

    [Code]
    public partial IEvaluator Evaluator { get; }

    /// <summary>The operands read as the operator asks, by the condition module's own rule.</summary>
    public Task<global::app.error.@this?> Validate() => Evaluator.Operands(Operator, Right);

    public Task<data.@this> Build()
        => Task.FromResult(Left.HasVariable || Right?.HasVariable == true ? Context.Ok() : Context.Error(new Unvarying("compare")));

    public async Task<data.@this<global::app.type.item.@bool.@this>> Start()
    {
        return await Assert.Compare(this);
    }
}
