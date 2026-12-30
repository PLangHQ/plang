using Key = global::app.module.crypto.type.encryption.key.@this;

namespace app.module.key;

/// <summary>
/// Creates an encryption key of the app's. plang can't make one, so it refuses.
/// PLang: create encryption key 'work', set as default
/// </summary>
[Action("create", Cacheable = false)]
public partial class Create : IContext
{
    [Default("default")]
    public partial data.@this<global::app.type.item.text.@this> Name { get; init; }

    /// <summary>Whether the new key becomes the default one.</summary>
    [Default(false)]
    public partial data.@this<global::app.type.item.@bool.@this> Default { get; init; }

    public Task<data.@this<Key>> Start()
    {
        return Task.FromResult(Context.Error<Key>(new global::app.error.@this(
            "plang can't make an encryption key yet: no key was created", "KeyNotSupported", 501)));
    }
}
