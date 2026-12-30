using Key = global::app.module.crypto.type.encryption.key.@this;

namespace app.module.key;

/// <summary>
/// Renames an encryption key of the app's. plang has none, so it refuses.
/// PLang: rename encryption key 'work' to 'office'
/// </summary>
[Action("rename", Cacheable = false)]
public partial class Rename : IContext
{
    public partial data.@this<global::app.type.item.text.@this> Name { get; init; }
    public partial data.@this<global::app.type.item.text.@this> NewName { get; init; }

    public Task<data.@this<Key>> Start()
    {
        return Task.FromResult(Context.Error<Key>(new global::app.error.@this(
            "plang has no encryption keys yet: no key was renamed", "KeyNotSupported", 501)));
    }
}
