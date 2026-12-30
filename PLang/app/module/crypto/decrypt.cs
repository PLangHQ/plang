namespace app.module.crypto;

/// <summary>
/// Decrypts an encrypted value, and takes the encryption off one that was open already where it was read. With a password
/// plang can't yet, and refuses.
/// </summary>
[Action("decrypt", Cacheable = false)]
public partial class Decrypt : IContext
{
    /// <summary>The encrypted value.</summary>
    [IsNotNull]
    public partial data.@this Value { get; init; }

    /// <summary>The password it was encrypted with; a value encrypted with a key says which key itself.</summary>
    public partial data.@this<global::app.type.item.text.@this>? Password { get; init; }

    public async Task<data.@this> Start()
    {
        if (Password is { IsInitialized: true })
            return Context.Error(new global::app.error.@this(
                "plang can't decrypt with a password yet: nothing was decrypted", "DecryptNotSupported", 501));
        return await Value.Decrypt();
    }
}
