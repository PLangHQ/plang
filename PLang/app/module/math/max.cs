using number = global::app.type.item.number.@this;

namespace app.module.math;

[Action("max"), global::app.Attributes.Calculation]
public partial class Max : IContext
{
    public partial data.@this A { get; init; }
    public partial data.@this B { get; init; }


    [Code]
    public partial global::app.module.math.code.IMath Math { get; }

    public async Task<data.@this<number>> Start() => await Math.Max(this);
}
