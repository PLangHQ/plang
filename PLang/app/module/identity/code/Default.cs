using app.error;
using app.module.signing.code;

namespace app.module.identity.code;

/// <summary>
/// Default identity provider: the identities are the app's own, held in the system actor's identity
/// setting (<c>%!identity%</c>, one row, <c>system!identity</c>): those in use, the first the one the app signs as, and
/// the archived ones, each holding its private key. The first, made at the first ask, signs the row it is saved in.
/// </summary>
public sealed class Default : global::app.module.setting.named.code.@this<Identity, setting.@this>, IIdentity
{
    public string Name => "default";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    public Task<data.@this<Identity>> Get(Get action) => Get(action.Name, action.Context);

    public async Task<data.@this<Identity>> Create(Create action)
    {
        var context = action.Context;
        // the name, whether it is the default, and the provider named are read whole: one given that doesn't read fails
        // the create with its own error
        return data.@this<Identity>.From(await action.Name.Use(named => action.Default.Use(async first =>
        {
            if (named.Clr<string>() is not { } name || string.IsNullOrWhiteSpace(name))
                return context.Error<Identity>(new ActionError("Identity name cannot be empty", "ValidationError", 400));
            return action.Provider is { IsInitialized: true }
                ? await action.Provider.Use(async provider => (data.@this)await Create(context, name, first.Value,
                    () => Task.FromResult(Make(context, name, provider.Clr<string>()))))
                : await Create(context, name, first.Value, () => Task.FromResult(Make(context, name)));
        })));
    }

    public Task<data.@this<Identity>> Archive(Archive action) => Archive(action.Name, action.Force, action.Context);

    public Task<data.@this<Identity>> Unarchive(Unarchive action) => Unarchive(action.Name, action.Context);

    public Task<data.@this<Identity>> SetDefault(SetDefault action) => SetDefault(action.Name, action.Context);

    public Task<data.@this<Identity>> Rename(Rename action) => Rename(action.Name, action.NewName, action.Context);

    public async Task<data.@this<global::app.module.identity.type.list>> List(global::app.actor.context.@this context)
    {
        var (setting, err) = await Setting(context);
        if (err != null) return context.Error<global::app.module.identity.type.list>(err);
        return context.Ok(setting!.List(context));
    }

    // A private key leaves the app only through a critical action, which asks more than a yes (why, who asked, what was
    // promised) and can block a scam: until there is one, export refuses, and nothing is asked.
    public Task<data.@this<Identity>> Export(Export action)
        => Task.FromResult(action.Context.Error<Identity>(new ActionError(
            "Exporting a private key waits for critical actions, which ask more than a yes before a key leaves the app; until then identity.export refuses.",
            "ExportWaitsForCriticalActions", 403)));

    private protected override Task<data.@this<Identity>> First(global::app.actor.context.@this context)
        => Task.FromResult(Make(context, "default"));

    // A new identity, its keys from the key provider named (the default when none), holding its private key.
    private data.@this<Identity> Make(global::app.actor.context.@this context, string name, string? providerName = null)
    {
        var app = context.App;
        var (keyProvider, keyResolveErr) = app.Code.Get<IKey>(providerName);
        if (keyResolveErr != null)
            return context.Error<Identity>(keyResolveErr);

        var (keys, keyErr) = keyProvider!.GenerateKeyPair();
        if (keyErr != null)
            return context.Error<Identity>(keyErr);

        var identity = new Identity(name, new global::app.type.item.sensitive.@this(keys!.PrivateKey,
            app.type.list[typeof(global::app.type.item.sensitive.@this)]), app.type.list[typeof(Identity)])
        {
            PublicKey = keys.PublicKey,
            Created = new(DateTimeOffset.UtcNow, app.type.list[typeof(global::app.type.item.datetime.@this)])
        };
        return context.Ok<Identity>(identity);
    }
}
