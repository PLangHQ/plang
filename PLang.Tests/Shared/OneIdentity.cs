using Identity = global::app.module.identity.Identity;
using IdData = global::app.data.@this<global::app.module.identity.Identity>;

namespace PLang.Tests.Shared;

/// <summary>
/// An identity provider for tests holding one keypair of its own: its identity, named <c>default</c>, is the app's
/// default and only one, and every identity action answers it. Its private key rides in memory with it.
/// </summary>
public class OneIdentity(string name, string publicKey, string privateKey) : global::app.module.identity.code.IIdentity
{
    /// <summary>A provider holding a keypair made now.</summary>
    public OneIdentity(string name) : this(name, Made()) { }

    private OneIdentity(string name, (string PublicKey, string PrivateKey) keys) : this(name, keys.PublicKey, keys.PrivateKey) { }

    private static (string, string) Made()
    {
        var (pair, _) = new global::app.module.signing.code.Ed25519().GenerateKeyPair();
        return (pair!.PublicKey, pair.PrivateKey);
    }

    public string Name => name;
    public bool IsBuiltIn { get; set; } = true;
    public string? Source { get; set; }

    /// <summary>The public key the provider's identity holds.</summary>
    public string PublicKey => publicKey;

    private Identity Mine(global::app.actor.context.@this context) => new("default", context.Text(privateKey),
        context.App.type.list[typeof(Identity)])
    {
        PublicKey = publicKey,
        Created = System.DateTimeOffset.FromUnixTimeSeconds(0),
    };

    private IdData Ok(global::app.actor.context.@this context) => context.Ok<Identity>(Mine(context));

    public Task<IdData> Get(global::app.module.identity.Get action) => Task.FromResult(Ok(action.Context));
    public Task<IdData> Default(global::app.actor.context.@this context) => Task.FromResult(Ok(context));
    public Task<IdData> Create(global::app.module.identity.Create action) => Task.FromResult(Ok(action.Context));
    public Task<IdData> Archive(global::app.module.identity.Archive action) => Task.FromResult(Ok(action.Context));
    public Task<IdData> Unarchive(global::app.module.identity.Unarchive action) => Task.FromResult(Ok(action.Context));
    public Task<IdData> SetDefault(global::app.module.identity.SetDefault action) => Task.FromResult(Ok(action.Context));
    public Task<IdData> Rename(global::app.module.identity.Rename action) => Task.FromResult(Ok(action.Context));
    public Task<IdData> Export(global::app.module.identity.Export action) => Task.FromResult(Ok(action.Context));

    public Task<global::app.data.@this<global::app.type.item.text.@this>> Key(Identity identity, global::app.actor.context.@this context)
        => Task.FromResult(context.Ok(context.Text(privateKey)));

    public Task<global::app.data.@this<global::app.module.identity.type.list>> List(global::app.actor.context.@this context)
        => Task.FromResult(context.Ok(new global::app.module.identity.type.list(new global::app.data.@this[] { Ok(context) },
            new global::app.type.item.list.@this<Identity>(context.App.type.list[typeof(global::app.type.item.list.@this<Identity>)]),
            context.App.type.list[typeof(global::app.module.identity.type.list)])));
}
