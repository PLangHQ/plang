namespace app.module.crypto;

/// <summary>
/// Decrypts bytes. plang has no encryption, so it refuses, as <see cref="encrypt"/> does.
/// </summary>
[Action("decrypt", Cacheable = false)]
public partial class decrypt : IContext
{
    /// <summary>The bytes to decrypt.</summary>
    [IsNotNull]
    public partial data.@this<global::app.type.item.binary.@this> Input { get; init; }

    public Task<data.@this<global::app.type.item.binary.@this>> Start()
        => Task.FromResult(data.@this<global::app.type.item.binary.@this>.From(Context.Error(new global::app.error.@this(
            "plang can't decrypt yet: nothing was decrypted", "DecryptNotSupported", 501))));
}
