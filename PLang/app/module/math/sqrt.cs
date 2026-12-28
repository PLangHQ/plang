using number = global::app.type.item.number.@this;

namespace app.module.math;

[Action("sqrt"), global::app.Attributes.Calculation]
public partial class Sqrt : IContext
{
    public partial data.@this Value { get; init; }

    [Code]
    public partial global::app.module.math.code.IMath Math { get; }

    public async Task<data.@this<number>> Start() => await Math.Sqrt(this);
}
