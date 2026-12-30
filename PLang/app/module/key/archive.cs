using Key = global::app.module.crypto.type.encryption.key.@this;

namespace app.module.key;

/// <summary>
/// Archives an encryption key of the app's. plang has none, so it refuses.
/// PLang: archive encryption key 'office'
/// PLang: archive encryption key 'office', force
/// </summary>
[Action("archive", Cacheable = false)]
public partial class Archive : IContext
{
    public partial data.@this<global::app.type.item.text.@this> Name { get; init; }

    /// <summary>When true, allows archiving even if it's the default key.</summary>
    [Default(false)]
    public partial data.@this<global::app.type.item.@bool.@this> Force { get; init; }

    public Task<data.@this<Key>> Start()
    {
        return Task.FromResult(Context.Error<Key>(new global::app.error.@this(
            "plang has no encryption keys yet: no key was archived", "KeyNotSupported", 501)));
    }
}
