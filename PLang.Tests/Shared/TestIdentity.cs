using Identity = global::app.module.identity.Identity;
using IdData = global::app.data.@this<global::app.module.identity.Identity>;

namespace PLang.Tests.Shared;

/// <summary>
/// In-memory <see cref="global::app.module.identity.code.IIdentity"/> for tests — one shared
/// identity (a real Ed25519 keypair generated once) held in memory, NOT round-tripped through the
/// signed settings store. The production provider saves the identity signed and re-reads+verifies
/// it on every resolution; a signed-Data canonicalization mismatch makes that read fail, so the
/// provider recreates the identity (keygen+sign+store) on every single call (~850ms). This skips
/// the store entirely so identity resolution is instant.
///
/// For fixtures that need an identity to sign with but don't test the identity PROVIDER itself
/// (those keep the real <see cref="global::app.module.identity.code.Default"/>).
/// </summary>
public sealed class TestIdentity : global::app.module.identity.code.IIdentity
{
    public string Name => "test-identity";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    // one keypair for every test (generating one is the slow part); each app gets its identity holding that app's type
    private static readonly (string PublicKey, string PrivateKey) _keys = Keys();

    /// <summary>The one identity's public key: who the no-crypto signer signs as, so an app holding this identity takes
    /// what it signed as its own (a resume's check).</summary>
    public static string PublicKey => _keys.PublicKey;

    private static (string, string) Keys()
    {
        var (kp, _) = new global::app.module.signing.code.Ed25519().GenerateKeyPair();
        return (kp!.PublicKey, kp.PrivateKey);
    }

    private static Identity Shared(global::app.actor.context.@this context) => new("default",
        context.Text(_keys.PrivateKey), context.App.type.list[typeof(Identity)])
    {
        PublicKey = _keys.PublicKey,
        Created = System.DateTimeOffset.FromUnixTimeSeconds(0),
    };

    private static IdData Ok(global::app.actor.context.@this context) => context.Ok<Identity>(Shared(context));

    public Task<IdData> Get(global::app.module.identity.Get action) => Task.FromResult(Ok(action.Context));
    public Task<IdData> Default(global::app.actor.context.@this context) => Task.FromResult(Ok(context));
    public Task<IdData> Create(global::app.module.identity.Create action) => Task.FromResult(Ok(action.Context));
    public Task<IdData> Archive(global::app.module.identity.Archive action) => Task.FromResult(Ok(action.Context));
    public Task<IdData> Unarchive(global::app.module.identity.Unarchive action) => Task.FromResult(Ok(action.Context));
    public Task<IdData> SetDefault(global::app.module.identity.SetDefault action) => Task.FromResult(Ok(action.Context));
    public Task<IdData> Rename(global::app.module.identity.Rename action) => Task.FromResult(Ok(action.Context));
    public Task<IdData> Export(global::app.module.identity.Export action) => Task.FromResult(Ok(action.Context));

    public Task<global::app.data.@this<global::app.type.item.text.@this>> Key(Identity identity, global::app.actor.context.@this context)
        => Task.FromResult(context.Ok(context.Text(_keys.PrivateKey)));

    public Task<global::app.data.@this<global::app.module.identity.type.list>> List(global::app.actor.context.@this context)
        => Task.FromResult(context.Ok(new global::app.module.identity.type.list(new global::app.data.@this[] { Ok(context) },
            new global::app.type.item.list.@this<Identity>(context.App.type.list[typeof(global::app.type.item.list.@this<Identity>)]),
            context.App.type.list[typeof(global::app.module.identity.type.list)])));
}
