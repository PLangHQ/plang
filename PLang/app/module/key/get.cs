using app.module.key.code;
using Key = global::app.module.crypto.type.encryption.key.@this;

namespace app.module.key;

/// <summary>
/// The half of an encryption key of the app's that a friend encrypts with, and nothing else of it; the default key's when
/// none is named, made when the app has none.
/// PLang: get my encryption key, write to %key%
/// </summary>
[Action("get")]
public partial class Get : IContext
{
    public partial data.@this<global::app.type.item.text.@this>? Name { get; init; }

    [Code]
    public partial IEncryption Encryption { get; }

    public async Task<data.@this<Key>> Start()
    {
        return await Encryption.Get(this);
    }
}
