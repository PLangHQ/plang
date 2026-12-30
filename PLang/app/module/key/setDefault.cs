using Key = global::app.module.crypto.type.encryption.key.@this;

namespace app.module.key;

/// <summary>
/// Makes an encryption key of the app's the default one. plang has none, so it refuses.
/// PLang: set 'work' as default encryption key
/// </summary>
[Action("setDefault", Cacheable = false)]
public partial class SetDefault : IContext
{
    public partial data.@this<global::app.type.item.text.@this> Name { get; init; }

    public Task<data.@this<Key>> Start()
    {
        return Task.FromResult(Context.Error<Key>(new global::app.error.@this(
            "plang has no encryption keys yet: the default was not set", "KeyNotSupported", 501)));
    }
}
