namespace app.module.crypto;

/// <summary>
/// Decrypts an encrypted value. plang has no encryption, so it refuses, as <see cref="Encrypt"/> does.
/// </summary>
[Action("decrypt", Cacheable = false)]
public partial class Decrypt : IContext
{
    /// <summary>The encrypted value.</summary>
    [IsNotNull]
    public partial data.@this Value { get; init; }

    /// <summary>The password it was encrypted with; a value encrypted with a key says which key itself.</summary>
    public partial data.@this<global::app.type.item.text.@this>? Password { get; init; }

    public Task<data.@this> Start()
    {
        return Task.FromResult(Context.Error(new global::app.error.@this(
            "plang can't decrypt yet: nothing was decrypted", "DecryptNotSupported", 501)));
    }
}
