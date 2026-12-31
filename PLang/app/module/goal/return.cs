namespace app.module.goal;

/// <summary>
/// Returns a value from the current goal. If the value is a failing Data, it propagates the error.
/// </summary>
[Action("return", Cacheable = false)]
public partial class Return : IContext
{
    public partial data.@this? Data { get; init; }

    /// <summary>How many goals above the one the step is in end too, as the step counts them (<c>2 levels up</c>). 0: only
    /// the step's own.</summary>
    [Default(0)]
    public partial data.@this<global::app.type.item.number.@this> Depth { get; init; }

    // The value returned, marked as the goal's return, leaving the goal the step is in and Depth above it; a depth
    // that didn't resolve is the answer. The number lowers itself at the engine's int return-depth slot, which counts
    // every goal that ends.
    public Task<data.@this> Start() => Depth.Use(depth =>
    {
        var result = Data ?? Context.Ok();
        result.Returned = true;
        result.ReturnDepth = System.Math.Clamp(depth.ToInt32(), 0, int.MaxValue - 1) + 1;
        return Task.FromResult(result);
    });
}
