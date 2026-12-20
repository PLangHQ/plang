using app.module.code;
using app.module.signing;
using app.module.signing.code;

namespace NoCtorProvider;

public class NoCtorSigningProvider : ISigning
{
    private readonly string _name;

    public NoCtorSigningProvider(string name) { _name = name; }

    public string Name => _name;
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    public (KeyPair? keys, app.error.@this? error) GenerateKeyPair()
        => (new KeyPair("pub", "priv"), null);

    public global::app.type.item.binary.@this Sign(global::app.type.item.binary.@this bytes, global::app.type.item.text.@this secret)
        => bytes;

    public bool Verify(global::app.type.item.binary.@this bytes, global::app.type.item.binary.@this signature,
        global::app.type.item.text.@this identity)
        => true;
}
