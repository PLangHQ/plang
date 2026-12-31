using Binary = global::app.type.item.binary.@this;

namespace app.module.crypto.code;

/// <summary>The lock plang ships: it leaves a key's secret as it is, so a saved key is as safe as the app's store.</summary>
public sealed class None : ILock
{
    public string Name => "none";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    public Task<data.@this<Binary>> Close(Binary secret, Binary bound, actor.context.@this context)
    {
        return Task.FromResult(context.Ok<Binary>(secret));
    }

    public Task<data.@this<Binary>> Open(Binary closed, Binary bound, actor.context.@this context)
    {
        return Task.FromResult(context.Ok<Binary>(closed));
    }
}
