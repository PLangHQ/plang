using number = global::app.type.item.number.@this;

namespace app.module.math;

[Action("round"), global::app.Attributes.Calculation]
public partial class Round : IContext
{
    public partial data.@this Value { get; init; }
    [Default(0)]
    public partial data.@this<global::app.type.item.number.@this> Decimals { get; init; }

    [Code]
    public partial global::app.module.math.code.IMath Math { get; }

    public async Task<data.@this<number>> Start() => await Math.Round(this);
}
