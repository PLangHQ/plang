using app.module.key.code;
using Key = global::app.module.crypto.type.encryption.key.@this;

namespace app.module.key;

/// <summary>
/// Puts an archived encryption key of the app's in use again.
/// PLang: unarchive encryption key 'office'
/// </summary>
[Action("unarchive", Cacheable = false)]
public partial class Unarchive : IContext
{
    public partial data.@this<global::app.type.item.text.@this> Name { get; init; }

    [Code]
    public partial IEncryption Encryption { get; }

    public async Task<data.@this<Key>> Start()
    {
        return await Encryption.Unarchive(this);
    }
}
