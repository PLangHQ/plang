using Key = global::app.module.crypto.type.encryption.key.@this;

namespace app.module.key;

/// <summary>
/// The half of an encryption key of the app's that a friend encrypts with; the default key's when none is named. plang
/// has none, so it refuses.
/// PLang: get my encryption key, write to %key%
/// </summary>
[Action("get")]
public partial class Get : IContext
{
    public partial data.@this<global::app.type.item.text.@this>? Name { get; init; }

    public Task<data.@this<Key>> Start()
    {
        return Task.FromResult(Context.Error<Key>(new global::app.error.@this(
            "plang has no encryption keys yet: there is none to get", "KeyNotSupported", 501)));
    }
}
