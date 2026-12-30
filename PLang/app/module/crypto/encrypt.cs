using app.module.key.code;
using Encryption = global::app.module.crypto.type.encryption.@this;

namespace app.module.crypto;

/// <summary>
/// Encrypts a value for the app itself, with one of its keys. For somebody else's key, or with a password, plang can't yet,
/// and refuses: what it is given never comes back as if it were encrypted.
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

    /// <summary>The algorithm to encrypt with. None: the crypto setting's.</summary>
    public partial data.@this<global::app.type.item.choice.@this<global::app.module.crypto.type.encryption.kind.@this>>? Algorithm { get; init; }

    [Code]
    public partial IEncryption Keys { get; }

    public async Task<data.@this<Encryption>> Start()
    {
        if (Password is { IsInitialized: true })
            return Context.Error<Encryption>(new global::app.error.@this(
                "plang can't encrypt with a password yet: nothing was encrypted", "EncryptNotSupported", 501));

        var algorithm = Algorithm is { IsInitialized: true } ? await Algorithm.Value()
            : (await Context.Setting.Get<setting.@this>()).Encryption;
        if (algorithm is null) return data.@this<Encryption>.From(Algorithm!);

        if (Key is not { IsInitialized: true }) return await Closed(await Keys.Default(Context), algorithm.Value);
        return data.@this<Encryption>.From(await Key.Use(async key =>
        {
            // one that holds a public half is somebody's to encrypt for; a name is one of the app's own
            if (key.PublicKey.Length > 0)
                return Context.Error(new global::app.error.@this(
                    "plang can't encrypt for somebody else's key yet: nothing was encrypted", "EncryptNotSupported", 501));
            return await Closed(await Keys.Get(key, Context), algorithm.Value);
        }));
    }

    // the value, closed by the key found; why, when none was
    private async Task<data.@this<Encryption>> Closed(data.@this<global::app.module.crypto.type.encryption.key.@this> found,
        global::app.module.crypto.type.encryption.kind.@this algorithm)
        => data.@this<Encryption>.From(await found.Use(key => Value.Encrypt(key, algorithm)));
}
