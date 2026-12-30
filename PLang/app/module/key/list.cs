using Key = global::app.module.crypto.type.encryption.key.@this;

namespace app.module.key;

/// <summary>
/// The app's encryption keys. plang has none, so it refuses.
/// PLang: list encryption keys, write to %keys%
/// </summary>
[Action("list")]
public partial class List : IContext
{
    public Task<data.@this<global::app.type.item.list.@this<Key>>> Start()
    {
        return Task.FromResult(Context.Error<global::app.type.item.list.@this<Key>>(new global::app.error.@this(
            "plang has no encryption keys yet: there is nothing to list", "KeyNotSupported", 501)));
    }
}
