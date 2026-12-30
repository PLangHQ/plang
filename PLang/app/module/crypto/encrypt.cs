using app.module.crypto.code;

namespace app.module.crypto;

/// <summary>
/// Encrypts a value for the app itself, with one of its keys; for a friend, with theirs; or with a password, for whoever
/// knows it.
/// </summary>
[Action("encrypt", Cacheable = false)]
public partial class Encrypt : IContext
{
    /// <summary>The value to encrypt, of any type.</summary>
    [IsNotNull]
    public partial data.@this Value { get; init; }

    /// <summary>How to encrypt it, laid over the crypto setting for this step alone: with a <c>key</c> (one of the app's by
    /// name, or a friend's) or a <c>password</c>, and by which <c>algorithm</c>. None: as the crypto setting says, which is
    /// with the app's default key.</summary>
    [Sensitive]
    public partial data.@this<setting.encryption.@this>? Encryption { get; init; }

    [Code]
    public partial ICrypto Crypto { get; }

    public async Task<data.@this<global::app.module.crypto.type.encryption.@this>> Start() => await Crypto.Encrypt(this);
}
