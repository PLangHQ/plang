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

    public async Task<data.@this> Start()
    {
        if (Password is not { IsInitialized: true }) return await Value.Decrypt();
        return await Value.Decrypt(new type.encryption.key.Password(Password, Context.App.type.list[typeof(type.encryption.key.@this)]));
    }
}
