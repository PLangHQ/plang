using app.module.assert.code;

namespace app.module.assert;

[Action("isNotNull")]
public partial class IsNotNull : IContext
{
    public partial data.@this? Value { get; init; }
    public partial data.@this<global::app.type.item.text.@this>? Message { get; init; }

    [Code]
    public partial IAssert Assert { get; }

    public Task<data.@this> Build()
        => Task.FromResult(Value?.HasVariable == true ? Context.Ok() : Context.Error(new Unvarying("isNotNull")));

    public async Task<data.@this<global::app.type.item.@bool.@this>> Start() =>
        await Assert.IsNotNull(this);
}
