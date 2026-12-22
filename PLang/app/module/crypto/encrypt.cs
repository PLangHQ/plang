namespace app.module.crypto;

/// <summary>
/// Encrypts bytes. plang has no encryption, so it refuses: what it is given never comes back as if it were encrypted.
/// </summary>
[Action("encrypt", Cacheable = false)]
public partial class encrypt : IContext
{
    /// <summary>The bytes to encrypt.</summary>
    [IsNotNull]
    public partial data.@this<global::app.type.item.binary.@this> Input { get; init; }

    public Task<data.@this<global::app.type.item.binary.@this>> Start()
        => Task.FromResult(data.@this<global::app.type.item.binary.@this>.From(Context.Error(new global::app.error.@this(
            "plang can't encrypt yet: nothing was encrypted", "EncryptNotSupported", 501))));
}
