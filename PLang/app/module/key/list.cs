using app.module.key.code;
using Key = global::app.module.crypto.type.encryption.key.@this;

namespace app.module.key;

/// <summary>
/// The app's encryption keys in use, the default first.
/// PLang: list encryption keys, write to %keys%
/// </summary>
[Action("list")]
public partial class List : IContext
{
    [Code]
    public partial IEncryption Encryption { get; }

    public async Task<data.@this<global::app.type.item.list.@this<Key>>> Start()
    {
        return await Encryption.List(Context);
    }
}
