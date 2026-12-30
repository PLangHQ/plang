namespace app.module.crypto;

/// <summary>
/// Encrypts a value: for the app itself, for whoever a key is, or with a password. plang has no encryption, so it refuses:
/// what it is given never comes back as if it were encrypted.
/// </summary>
[Action("encrypt", Cacheable = false)]
public partial class Encrypt : IContext
{
    /// <summary>The value to encrypt, of any type.</summary>
    [IsNotNull]
    public partial data.@this Value { get; init; }

    /// <summary>The key to encrypt with: one of the app's by name, or a friend's. None: the app's default.</summary>
    public partial data.@this<global::app.module.crypto.type.encryption.key.@this>? Key { get; init; }

    /// <summary>The password to encrypt with, in place of a key.</summary>
    public partial data.@this<global::app.type.item.text.@this>? Password { get; init; }

    /// <summary>The algorithm to encrypt with.</summary>
    public partial data.@this<global::app.type.item.text.@this>? Algorithm { get; init; }

    public Task<data.@this> Start()
    {
        return Task.FromResult(Context.Error(new global::app.error.@this(
            "plang can't encrypt yet: nothing was encrypted", "EncryptNotSupported", 501)));
    }
}
