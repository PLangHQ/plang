using app.module.key.code;
using Key = global::app.module.crypto.type.encryption.key.@this;

namespace app.module.key;

/// <summary>
/// Makes an encryption key of the app's the default one.
/// PLang: set 'work' as default encryption key
/// </summary>
[Action("setDefault", Cacheable = false)]
public partial class SetDefault : IContext
{
    public partial data.@this<global::app.type.item.text.@this> Name { get; init; }

    [Code]
    public partial IEncryption Encryption { get; }

    public async Task<data.@this<Key>> Start()
    {
        return await Encryption.SetDefault(this);
    }
}
