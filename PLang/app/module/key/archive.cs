using app.module.key.code;
using Key = global::app.module.crypto.type.encryption.key.@this;

namespace app.module.key;

/// <summary>
/// Archives an encryption key of the app's: it closes nothing new, and still opens what it closed.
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

    [Code]
    public partial IEncryption Encryption { get; }

    public async Task<data.@this<Key>> Start()
    {
        return await Encryption.Archive(this);
    }
}
