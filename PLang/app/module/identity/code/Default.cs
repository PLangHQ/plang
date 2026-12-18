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
        if ((action.Name == null ? null : (await action.Name.Value())?.Clr<string>()) is not { } name)
            return await ((IIdentity)this).Default(context);

        var (setting, err) = await Setting(context);
        if (err != null) return context.Error<Identity>(err);
        if (setting!.Get(name) is not { } identity) return context.Error<Identity>(setting.Missing(name));
        return context.Ok<Identity>(identity);
    }

    public async Task<data.@this<Identity>> Create(Create action)
    {
        var context = action.Context;
        var name = (await action.Name.Value())?.Clr<string>();
        if (string.IsNullOrWhiteSpace(name))
            return context.Error<Identity>(new ActionError("Identity name cannot be empty", "ValidationError", 400));

        var (setting, err) = await Setting(context);
        if (err != null) return context.Error<Identity>(err);
        if (setting!.Get(name) != null) return context.Error<Identity>(setting.Duplicate(name));
        if (await Consent(context, $"create the identity '{name}'", name) is { } refused)
            return data.@this<Identity>.From(refused);

        var first = await action.Default.ToBooleanAsync();
        var provider = action.Provider == null ? null : (await action.Provider.Value())?.Clr<string>();
        // the identities as they are now, inside the change: a create made meanwhile is in them, never written over
        return await Change(async () =>
        {
            var (now, nowErr) = await Setting(context);
            if (nowErr != null) return context.Error<Identity>(nowErr);
            if (now!.Get(name) != null) return context.Error<Identity>(now.Duplicate(name));

            var made = await Make(context, name, provider);
            if (await made.Value() is not { } identity) return made;
            // a new default goes first, in the same write: the store never holds a moment with another first
            var next = (global::app.module.identity.setting.@this)now.Copy();
            if (next.Add(identity, first) is { } error) return context.Error<Identity>(error);
            var saved = await context.App.actor.list.System.Setting.Save(next);
            if (!saved.Success) return data.@this<Identity>.From(saved);
            return context.Ok<Identity>(identity);
        });
    }

    public async Task<data.@this<Identity>> Archive(Archive action)
    {
        var context = action.Context;
        var name = (await action.Name.Value())!.Clr<string>()!;
        var force = await action.Force.ToBooleanAsync();
        var (setting, err) = await Setting(context);
        if (err != null) return context.Error<Identity>(err);

        if (setting!.Get(name) is not { } identity) return context.Error<Identity>(setting.Missing(name));
        if (setting.IsArchived(identity)) return context.Ok<Identity>(identity);
        // asked of a copy first, so a refused archive asks no consent
        if (((global::app.module.identity.setting.@this)setting.Copy()).Archive(identity, force) is { } refusal)
            return context.Error<Identity>(refusal);
        if (await Consent(context, $"archive the identity '{identity.Name}'", identity.Name) is { } refused)
            return data.@this<Identity>.From(refused);

        return await Change(async () =>
        {
            var (now, nowErr) = await Setting(context);
            if (nowErr != null) return context.Error<Identity>(nowErr);
            var next = (global::app.module.identity.setting.@this)now!.Copy();
            if (next.Get(name) is not { } identity) return context.Error<Identity>(next.Missing(name));
            if (next.IsArchived(identity)) return context.Ok<Identity>(identity);
            // asked again as the identities are now: one made the default meanwhile is archived only by force
            if (next.Archive(identity, force) is { } error) return context.Error<Identity>(error);
            var saved = await context.App.actor.list.System.Setting.Save(next);
            if (!saved.Success) return data.@this<Identity>.From(saved);
            return context.Ok<Identity>(identity);
        });
    }

    public async Task<data.@this<Identity>> Unarchive(Unarchive action)
    {
        var context = action.Context;
        var name = (await action.Name.Value())!.Clr<string>()!;
        var (setting, err) = await Setting(context);
        if (err != null) return context.Error<Identity>(err);

        if (setting!.Get(name) is not { } identity) return context.Error<Identity>(setting.Missing(name));
        if (!setting.IsArchived(identity)) return context.Ok<Identity>(identity);
        if (await Consent(context, $"unarchive the identity '{identity.Name}'", identity.Name) is { } refused)
            return data.@this<Identity>.From(refused);

        return await Change(async () =>
        {
            var (now, nowErr) = await Setting(context);
            if (nowErr != null) return context.Error<Identity>(nowErr);
            var next = (global::app.module.identity.setting.@this)now!.Copy();
            if (next.Get(name) is not { } identity) return context.Error<Identity>(next.Missing(name));
            if (!next.IsArchived(identity)) return context.Ok<Identity>(identity);
            if (next.Unarchive(identity) is { } error) return context.Error<Identity>(error);
            var saved = await context.App.actor.list.System.Setting.Save(next);
            if (!saved.Success) return data.@this<Identity>.From(saved);
            return context.Ok<Identity>(identity);
        });
    }

    public async Task<data.@this<Identity>> SetDefault(SetDefault action)
    {
        var context = action.Context;
        var name = (await action.Name.Value())?.Clr<string>() ?? "";
        var archived = new ActionError($"Cannot set archived identity '{name}' as default", "ArchivedIdentity", 400);
        var (setting, err) = await Setting(context);
        if (err != null) return context.Error<Identity>(err);

        if (setting!.Get(name) is not { } identity) return context.Error<Identity>(setting.Missing(name));
        if (setting.IsArchived(identity)) return context.Error<Identity>(archived);
        if (identity == setting.Default) return context.Ok<Identity>(identity);
        if (await Consent(context, $"make the identity '{identity.Name}' the app's default", identity.Name) is { } refused)
            return data.@this<Identity>.From(refused);

        return await Change(async () =>
        {
            var (now, nowErr) = await Setting(context);
            if (nowErr != null) return context.Error<Identity>(nowErr);
            var next = (global::app.module.identity.setting.@this)now!.Copy();
            if (next.Get(name) is not { } identity) return context.Error<Identity>(next.Missing(name));
            if (next.IsArchived(identity)) return context.Error<Identity>(archived);
            // the first moves in one write: the store never holds a moment with another first
            next.Default = identity;
            var saved = await context.App.actor.list.System.Setting.Save(next);
            if (!saved.Success) return data.@this<Identity>.From(saved);
            return context.Ok<Identity>(identity);
        });
    }

    public async Task<data.@this<Identity>> Rename(Rename action)
    {
        var context = action.Context;
        var newName = (await action.NewName.Value())?.Clr<string>();
        if (string.IsNullOrWhiteSpace(newName))
            return context.Error<Identity>(new ActionError("New name cannot be empty", "ValidationError", 400));
        var name = (await action.Name.Value())!.Clr<string>()!;

        var (setting, err) = await Setting(context);
        if (err != null) return context.Error<Identity>(err);
        if (setting!.Get(name) is not { } identity) return context.Error<Identity>(setting.Missing(name));
        if (setting.Get(newName) != null) return context.Error<Identity>(setting.Duplicate(newName));
        if (await Consent(context, $"rename the identity '{identity.Name}' to '{newName}'", identity.Name) is { } refused)
            return data.@this<Identity>.From(refused);

        // one row holds every identity, so the rename is one write, of the identities as they are now: a change made
        // meanwhile is kept
        return await Change(async () =>
        {
            var (now, nowErr) = await Setting(context);
            if (nowErr != null) return context.Error<Identity>(nowErr);
            var next = (global::app.module.identity.setting.@this)now!.Copy();
            if (next.Get(name) is not { } identity) return context.Error<Identity>(next.Missing(name));
            if (next.Rename(identity, newName) is { } error) return context.Error<Identity>(error);
            var saved = await context.App.actor.list.System.Setting.Save(next);
            if (!saved.Success) return data.@this<Identity>.From(saved);
            return context.Ok<Identity>(next.Get(newName)!);
        });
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
        return await Change(async () =>
        {
            var (now, err) = await Setting(context);
            if (err != null) return asker.Error<Identity>(err);
            if (now!.Default is { } identity) return asker.Ok<Identity>(identity);

            var made = await Make(context, "default");
            if (await made.Value() is not { } first) return asker.Error<Identity>(made.Error!);
            // nothing is in memory before the store holds it: not saved, the save's error is the answer, whole
            var next = (global::app.module.identity.setting.@this)now.Copy();
            if (next.Add(first, true) is { } error) return asker.Error<Identity>(error);
            var saved = await context.App.actor.list.System.Setting.Save(next);
            if (!saved.Success) return asker.Error<Identity>(saved.Error!);
            return asker.Ok<Identity>(first);
        });
    }

    // The asking actor's yes to what changes the app's identities — asked every time, the one consent door: an "always"
    // counts for this time alone, nothing of it kept. Null on a yes; else the answer (the denial, or the ask that
    // suspended the goal).
    private async Task<data.@this?> Consent(global::app.actor.context.@this context, string what, string name)
    {
        var actor = context.Actor;
        var request = global::app.type.item.permission.@this.Request(actor, "identity:" + name, global::app.type.item.permission.Verb.write);
        var answer = await actor.Permission.Ask($"Allow {actor.Name} to {what}? (y/n)", request, context,
            _ => Task.FromResult(context.Ok()));
        if (answer.Success && !answer.Exits) return null;
        return answer;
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

    // change, one at a time: waits its turn, unless this flow already holds it. What runs inside a change in the same
    // flow goes through the gate unheld — so a key or signing provider, called from inside a change, must not start
    // identity changes in parallel there: they would all be inside, none waiting on another.
    private async Task<T> Change<T>(Func<Task<T>> change)
    {
        if (_inside.Value) return await change();
        await _make.WaitAsync();
        _inside.Value = true;
        try { return await change(); }
        finally
        {
            _inside.Value = false;
            _make.Release();
        }
    }
}
