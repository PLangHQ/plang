using app.module.key.code;
using Key = global::app.module.crypto.type.encryption.key.@this;

namespace app.module.key;

/// <summary>
/// Renames an encryption key of the app's: the same key, under another name.
/// PLang: rename encryption key 'work' to 'office'
/// </summary>
[Action("rename", Cacheable = false)]
public partial class Rename : IContext
{
    public partial data.@this<global::app.type.item.text.@this> Name { get; init; }
    public partial data.@this<global::app.type.item.text.@this> NewName { get; init; }

    [Code]
    public partial IEncryption Encryption { get; }

    public async Task<data.@this<Key>> Start()
    {
        return await Encryption.Rename(this);
    }
}
