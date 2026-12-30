using app.module.key.code;
using Key = global::app.module.crypto.type.encryption.key.@this;

namespace app.module.key;

/// <summary>
/// Creates an encryption key of the app's.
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

    [Code]
    public partial IEncryption Encryption { get; }

    public async Task<data.@this<Key>> Start()
    {
        return await Encryption.Create(this);
    }
}
