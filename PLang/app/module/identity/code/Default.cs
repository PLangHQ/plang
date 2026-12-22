using app.error;
using app.module;
using app.module.identity;

using app.module.code;
using app.module.signing.code;

namespace app.module.identity.code;

/// <summary>
/// Default identity provider: the identities are the app's own, held in the system actor's identity
/// setting (<c>%!identity%</c>, one row, <c>system!identity</c>): those in use, the first the one the app signs as, and
/// the archived ones, each holding its private key. The setting answers for its identities; a change is made on a copy
/// of it, which changes itself, and is one save of that row.
/// </summary>
public sealed class Default : IIdentity
{
    public string Name => "default";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    public async Task<data.@this<Identity>> Get(Get action)
    {
        var context = action.Context;
        // none named is the default; a name given is read whole: one that doesn't read fails the get with its own error,
        // never answering the default in its place
        if (action.Name is not { IsInitialized: true }) return await ((IIdentity)this).Default(context);
        return data.@this<Identity>.From(await action.Name.Use(async name => await Named(context, name.Clr<string>()!)));
    }

    // the identity in use or archived under name
    private async Task<data.@this<Identity>> Named(global::app.actor.context.@this context, string name)
    {
        var (setting, err) = await Setting(context);
        if (err != null) return context.Error<Identity>(err);
        if (setting!.Get(name) is not { } identity) return context.Error<Identity>(setting.Missing(name));
        return context.Ok<Identity>(identity);
    }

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
                ? await action.Provider.Use(async provider => (data.@this)await Created(context, name, first.Value, provider.Clr<string>()))
                : await Created(context, name, first.Value, null);
        })));
    }

    // a new identity named name, made by provider (none: the default one), first when first
    private async Task<data.@this<Identity>> Created(global::app.actor.context.@this context, string name, bool first, string? provider)
        => await Change(context, async next =>
        {
            // a name taken is refused before a key is made
            if (next.Get(name) != null) return context.Error<Identity>(next.Duplicate(name));
            var made = await Make(context, name, provider);
            if (await made.Value() is not { } identity) return made;
            // a new default goes first, in the same write: the store never holds a moment with another first
            if (next.Add(identity, first) is { } error) return context.Error<Identity>(error);
            return context.Ok<Identity>(identity);
        });

    public async Task<data.@this<Identity>> Archive(Archive action)
    {
        var context = action.Context;
        // the name and the force are read whole: one that doesn't read fails the archive with its own error. One archived
        // already is as asked; the default is archived only by force
        return data.@this<Identity>.From(await action.Name.Use(name => action.Force.Use(async force =>
            (data.@this)await Change(context, name.Clr<string>()!, (next, identity) => next.IsArchived(identity) ? null : next.Archive(identity, force.Value)))));
    }

    public async Task<data.@this<Identity>> Unarchive(Unarchive action)
    {
        var context = action.Context;
        // the name is read whole: one that doesn't read fails the unarchive with its own error. One in use already is as
        // asked
        return data.@this<Identity>.From(await action.Name.Use(async name =>
            (data.@this)await Change(context, name.Clr<string>()!, (next, identity) => next.IsInUse(identity) ? null : next.Unarchive(identity))));
    }

    public async Task<data.@this<Identity>> SetDefault(SetDefault action)
    {
        var context = action.Context;
        // the name is read whole: one that doesn't read fails with its own error, never "not found". The first moves in
        // one write: the store never holds a moment with another first; the default already is as asked
        return data.@this<Identity>.From(await action.Name.Use(async named =>
        {
            var name = named.Clr<string>()!;
            return await Change(context, name, (next, identity) =>
            {
                if (next.IsArchived(identity)) return new ActionError($"Cannot set archived identity '{name}' as default", "ArchivedIdentity", 400);
                next.Default = identity;
                return null;
            });
        }));
    }

    public async Task<data.@this<Identity>> Rename(Rename action)
    {
        var context = action.Context;
        // the new name and the name are read whole: one that doesn't read fails the rename with its own error. One row
        // holds every identity, so the rename is one write, of the identities as they are now: a change made meanwhile is
        // kept
        return data.@this<Identity>.From(await action.NewName.Use(renamed => action.Name.Use(async name =>
        {
            if (renamed.Clr<string>() is not { } newName || string.IsNullOrWhiteSpace(newName))
                return context.Error<Identity>(new ActionError("New name cannot be empty", "ValidationError", 400));
            return await Change(context, name.Clr<string>()!, (next, identity) => next.Rename(identity, newName));
        })));
    }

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

    /// <summary>The identity the app signs as: the setting's default; with none, one made now and saved, its row signed by
    /// itself (the settings' save signs it). The store is read and written as the app's System, whoever asks; the answer
    /// is the asker's.</summary>
    async Task<data.@this<Identity>> IIdentity.Default(global::app.actor.context.@this asker)
    {
        var context = asker.App.actor.list.System.Context;
        // what is there answers at once, nothing made; rows that can't be read are answered inside, by the make's read
        var (setting, _) = await Setting(context);
        if (setting?.Default is { } identity) return asker.Ok<Identity>(identity);

        // the default is made once: of two first asks at once, the second waits, finds what the first made, and
        // answers it — never a second identity, which would leave what the first one signed verifying against none
        return await Change(asker, async next =>
        {
            if (next.Default is { } identity) return asker.Ok<Identity>(identity);
            var made = await Make(context, "default");
            if (await made.Value() is not { } first) return asker.Error<Identity>(made.Error!);
            // nothing is in memory before the store holds it: not saved, the save's error is the answer, whole
            if (next.Add(first, true) is { } error) return asker.Error<Identity>(error);
            return asker.Ok<Identity>(first);
        });
    }

    // The app's own identities are the system actor's: its identity setting, whichever actor asks. Its rows
    // are read first — a read before them would see none and a save would overwrite them; rows that could
    // not be read are the error, never an empty list (a default made then would replace them).
    private async Task<(setting.@this? Setting, global::app.error.@this? Error)> Setting(global::app.actor.context.@this context)
    {
        var system = context.App.actor.list.System.Setting;
        var loaded = await system.Load();
        if (!loaded.Success) return (null, loaded.Error);
        return (await system.Get<setting.@this>(), null);
    }

    // A new identity, its keys from the key provider named (the default when none), holding its private key.
    private async Task<data.@this<Identity>> Make(global::app.actor.context.@this context, string name, string? providerName = null)
    {
        var app = context.App;
        var (keyProvider, keyResolveErr) = app.Code.Get<IKey>(providerName);
        if (keyResolveErr != null)
            return context.Error<Identity>(keyResolveErr);

        var (keys, keyErr) = keyProvider!.GenerateKeyPair();
        if (keyErr != null)
            return context.Error<Identity>(keyErr);

        var identity = new Identity(name, new global::app.type.item.text.@this(keys!.PrivateKey,
            app.type.list[typeof(global::app.type.item.text.@this)]), app.type.list[typeof(Identity)])
        {
            PublicKey = keys.PublicKey,
            Created = await (await context.Variable.Get("NowUtc")).Value<global::app.type.item.datetime.@this>()
        };
        return context.Ok<Identity>(identity);
    }

    // The app's identities change one change at a time: each reads the list inside, so none writes over another's.
    private readonly SemaphoreSlim _make = new(1, 1);

    // Whether this flow is inside a change already: a change's save signs its row, and that signing may ask for the
    // default (and make it) — inside the same flow it goes on at once, never waiting on the change it is part of.
    private readonly AsyncLocal<bool> _inside = new();

    // A change of the identity the app holds under the name: the change answers why it can't, or nothing; the answer is
    // that identity as the copy holds it after (a renamed one under its new name).
    private Task<data.@this<Identity>> Change(global::app.actor.context.@this context, string name,
        Func<setting.@this, Identity, global::app.error.@this?> change)
        => Change(context, next =>
        {
            if (next.Get(name) is not { } identity) return Task.FromResult(context.Error<Identity>(next.Missing(name)));
            if (change(next, identity) is { } error) return Task.FromResult(context.Error<Identity>(error));
            return Task.FromResult(context.Ok<Identity>(next.Get(identity)!));
        });

    // One change of the app's identities, as the step says (a step is the app's own code; what may run is the access
    // gate's): the setting as it is now, a copy of it the change makes on itself, and the copy saved; its answer, in
    // context, is the change's. A change that fails answers at once, and one that leaves the copy as it was (both lists
    // the served ones: a change makes new lists, never changes one) is as asked already: it saves nothing. A failed save
    // answers its error whole.
    // One at a time: a change waits its turn, unless this flow already holds it; nothing in it waits on a person. What
    // runs inside a change in the same flow goes through the gate unheld — so a key or signing provider, called from
    // inside a change, must not start identity changes in parallel there: they would all be inside, none waiting on
    // another.
    private async Task<data.@this<Identity>> Change(global::app.actor.context.@this context,
        Func<setting.@this, Task<data.@this<Identity>>> change)
    {
        var gate = !_inside.Value;
        if (gate)
        {
            await _make.WaitAsync();
            _inside.Value = true;
        }
        try
        {
            var (now, err) = await Setting(context);
            if (err != null) return context.Error<Identity>(err);
            var next = (setting.@this)now!.Copy();
            var answer = await change(next);
            if (!answer.Success) return answer;
            if (ReferenceEquals(next.Identity, now.Identity) && ReferenceEquals(next.Archived, now.Archived)) return answer;
            var saved = await context.App.actor.list.System.Setting.Save(next);
            if (!saved.Success) return context.Error<Identity>(saved.Error!);
            return answer;
        }
        finally
        {
            if (gate)
            {
                _inside.Value = false;
                _make.Release();
            }
        }
    }
}
