using app.module.crypto.code;

namespace app.module.crypto;

/// <summary>
/// Decrypts an encrypted value, and takes the encryption off one that was open already where it was read. With a password
/// only the password is tried, never the app's keys after it.
/// </summary>
[Action("decrypt", Cacheable = false)]
public partial class Decrypt : IContext
{
    /// <summary>The encrypted value.</summary>
    [IsNotNull]
    public partial data.@this Value { get; init; }

    /// <summary>The password it was encrypted with; a value encrypted with a key says which key itself.</summary>
    [Sensitive]
    public partial data.@this<global::app.type.item.sensitive.@this>? Password { get; init; }

    [Code]
    public partial ICrypto Crypto { get; }

    public async Task<data.@this> Start() => await Crypto.Decrypt(this);
}
