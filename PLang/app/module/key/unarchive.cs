using Key = global::app.module.crypto.type.encryption.key.@this;

namespace app.module.key;

/// <summary>
/// Restores an archived encryption key of the app's. plang has none, so it refuses.
/// PLang: unarchive encryption key 'office'
/// </summary>
[Action("unarchive", Cacheable = false)]
public partial class Unarchive : IContext
{
    public partial data.@this<global::app.type.item.text.@this> Name { get; init; }

    public Task<data.@this<Key>> Start()
    {
        return Task.FromResult(Context.Error<Key>(new global::app.error.@this(
            "plang has no encryption keys yet: no key was unarchived", "KeyNotSupported", 501)));
    }
}
