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

    public Task<app.data.@this> Sign(sign action, app.module.identity.Identity identity)
        => Task.FromResult(action.Context.Ok());

    public Task<app.data.@this<global::app.type.item.@bool.@this>> Verify(verify action)
        => Task.FromResult(action.Context.Ok<global::app.type.item.@bool.@this>(true));
}
