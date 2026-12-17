using app.error;
using app.module;
using app.module.identity;

using app.module.code;
using app.module.signing.code;

namespace app.module.identity.code;

/// <summary>
/// Default identity provider: the identities are the app's own, held in the system actor's identity
/// setting (<c>%!identity%</c>, one row, <c>system!identity</c>): those in use, the first the one the app signs as, and
/// the archived ones. Their private keys are kept in a row of their own, the key setting, by public key.
/// </summary>
public sealed class Default : IIdentity
{
    public string Name => "default";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    public async Task<data.@this<Identity>> Get(Get action)
    {
        var name = action.Name == null ? null : (await action.Name.Value())?.Clr<string>();
        return name == null ? await ((IIdentity)this).Default(action.Context) : await Load(action.Context, name);
    }

    public async Task<data.@this<Identity>> Create(Create action)
    {
        var context = action.Context;
        var name = (await action.Name.Value())?.Clr<string>();
        if (string.IsNullOrWhiteSpace(name))
            return context.Error<Identity>(new ActionError("Identity name cannot be empty", "ValidationError", 400));

        var (setting, err) = await Setting(context);
        if (err != null) return context.Error<Identity>(err);
        if (Find(setting!, name, context) != null)
            return context.Error<Identity>(new ActionError($"Identity '{name}' already exists", "DuplicateName", 409));
        if (await Consent(context, $"create the identity '{name}'", name) is { } refused)
            return data.@this<Identity>.From(refused);

        var first = await action.Default.ToBooleanAsync();
        // the list as it is now, inside the change: a create made meanwhile is in it, never written over
        return await Change(async () =>
        {
            var (now, nowErr) = await Setting(context);
            if (nowErr != null) return context.Error<Identity>(nowErr);
            if (Find(now!, name, context) != null)
                return context.Error<Identity>(new ActionError($"Identity '{name}' already exists", "DuplicateName", 409));

            var made = await Make(context, name, (action.Provider == null ? null : (await action.Provider.Value())?.Clr<string>()));
            if (await made.Value() is not { } identity) return made;

            // a new default goes first, in the same write: the store never holds a moment with another first
            var inUse = InUse(now!, context);
            // the first identity is the default
            if (inUse.Count == 0) return await Take(context, now!, identity);
            if (first) inUse.Insert(0, identity); else inUse.Add(identity);
            if (await Keep(context, identity) is { Success: false } unkept) return data.@this<Identity>.From(unkept);
            var result = await Store(context, now!, inUse, Archived(now!, context));
            if (!result.Success) return data.@this<Identity>.From(result);

            // the next ask answers the new default; whatever holds the old one keeps it
            if (first) context.App.actor.list.System.Identity = null;
            return context.Ok<Identity>(identity);
        });
    }

    public async Task<data.@this<Identity>> Archive(Archive action)
    {
        var context = action.Context;
        var name = (await action.Name.Value())!.Clr<string>()!;
        var (setting, err) = await Setting(context);
        if (err != null) return context.Error<Identity>(err);
        var force = await action.Force.ToBooleanAsync();

        if (Find(Archived(setting!, context), name) is { } archived) return context.Ok<Identity>(archived);
        var inUse = InUse(setting!, context);
        if (Find(inUse, name) is not { } identity)
            return context.Error<Identity>(new ActionError($"Identity '{name}' not found", "NotFound", 404));
        if (await At(inUse, identity, context) == 0 && !force) return CannotArchiveDefault(context);
        if (await Consent(context, $"archive the identity '{identity.Name}'", identity.Name) is { } refused)
            return data.@this<Identity>.From(refused);

        return await Change(async () =>
        {
            var (now, nowErr) = await Setting(context);
            if (nowErr != null) return context.Error<Identity>(nowErr);
            var archivedNow = Archived(now!, context);
            if (Find(archivedNow, identity.Name) is { } already) return context.Ok<Identity>(already);
            var rows = InUse(now!, context);
            if (Find(rows, identity.Name) is not { } row)
                return context.Error<Identity>(new ActionError($"Identity '{identity.Name}' not found", "NotFound", 404));
            // checked again as the rows are now: one made the default meanwhile is the default, archived only by force
            var at = await At(rows, row, context);
            if (at == 0 && !force) return CannotArchiveDefault(context);
            rows.RemoveAt(at);
            archivedNow.Add(row);
            var saveResult = await Store(context, now!, rows, archivedNow);
            if (!saveResult.Success) return data.@this<Identity>.From(saveResult);
            if (at == 0) context.App.actor.list.System.Identity = null;
            return context.Ok<Identity>(row);
        });
    }

    public async Task<data.@this<Identity>> Unarchive(Unarchive action)
    {
        var context = action.Context;
        var name = (await action.Name.Value())!.Clr<string>()!;
        var (setting, err) = await Setting(context);
        if (err != null) return context.Error<Identity>(err);

        if (Find(Archived(setting!, context), name) is not { } identity)
            return Find(InUse(setting!, context), name) is { } inUse
                ? context.Ok<Identity>(inUse)
                : context.Error<Identity>(new ActionError($"Identity '{name}' not found", "NotFound", 404));
        if (await Consent(context, $"unarchive the identity '{identity.Name}'", identity.Name) is { } refused)
            return data.@this<Identity>.From(refused);

        return await Change(async () =>
        {
            var (now, nowErr) = await Setting(context);
            if (nowErr != null) return context.Error<Identity>(nowErr);
            var archived = Archived(now!, context);
            var rows = InUse(now!, context);
            if (Find(archived, identity.Name) is not { } row)
                return Find(rows, identity.Name) is { } back ? context.Ok<Identity>(back)
                    : context.Error<Identity>(new ActionError($"Identity '{identity.Name}' not found", "NotFound", 404));
            archived.RemoveAt(await At(archived, row, context));
            rows.Add(row);
            var saveResult = await Store(context, now!, rows, archived);
            if (!saveResult.Success) return data.@this<Identity>.From(saveResult);
            return context.Ok<Identity>(row);
        });
    }

    public async Task<data.@this<Identity>> SetDefault(SetDefault action)
    {
        var context = action.Context;
        var name = (await action.Name.Value())?.Clr<string>() ?? "";
        var (setting, err) = await Setting(context);
        if (err != null) return context.Error<Identity>(err);

        if (Find(Archived(setting!, context), name) != null)
            return context.Error<Identity>(new ActionError($"Cannot set archived identity '{name}' as default", "ArchivedIdentity", 400));
        var inUse = InUse(setting!, context);
        if (Find(inUse, name) is not { } target)
            return context.Error<Identity>(new ActionError($"Identity '{name}' not found", "NotFound", 404));
        if (await At(inUse, target, context) == 0) return context.Ok<Identity>(target);
        if (await Consent(context, $"make the identity '{target.Name}' the app's default", target.Name) is { } refused)
            return data.@this<Identity>.From(refused);

        return await Change(async () =>
        {
            var (now, nowErr) = await Setting(context);
            if (nowErr != null) return context.Error<Identity>(nowErr);
            if (Find(Archived(now!, context), target.Name) != null)
                return context.Error<Identity>(new ActionError($"Cannot set archived identity '{target.Name}' as default", "ArchivedIdentity", 400));
            var rows = InUse(now!, context);
            if (Find(rows, target.Name) is not { } chosen)
                return context.Error<Identity>(new ActionError($"Identity '{target.Name}' not found", "NotFound", 404));

            // the first moves in one write: the store never holds a moment with another first
            rows.RemoveAt(await At(rows, chosen, context));
            rows.Insert(0, chosen);
            var saveResult = await Store(context, now!, rows, Archived(now!, context));
            if (!saveResult.Success) return data.@this<Identity>.From(saveResult);

            // the next ask answers the new default; whatever holds the old one keeps it
            context.App.actor.list.System.Identity = null;
            return context.Ok<Identity>(chosen);
        });
    }

    public async Task<data.@this<Identity>> Rename(Rename action)
    {
        var context = action.Context;
        var newName = (await action.NewName.Value())?.Clr<string>();
        if (string.IsNullOrWhiteSpace(newName))
            return context.Error<Identity>(new ActionError("New name cannot be empty", "ValidationError", 400));

        var loadResult = await Load(context, (await action.Name.Value())!.Clr<string>()!);
        if (await loadResult.Value() is not { } identity) return loadResult;

        var (setting, err) = await Setting(context);
        if (err != null) return context.Error<Identity>(err);
        if (Find(setting!, newName, context) != null)
            return context.Error<Identity>(new ActionError($"Identity '{newName}' already exists", "DuplicateName", 409));
        if (await Consent(context, $"rename the identity '{identity.Name}' to '{newName}'", identity.Name) is { } refused)
            return data.@this<Identity>.From(refused);

        return await Change(async () =>
        {
            // One row holds every identity, so the rename is one write — of the rows as they are now, inside the change,
            // so a change made meanwhile is kept.
            var oldName = identity.Name;
            var (now, nowErr) = await Setting(context);
            if (nowErr != null) return context.Error<Identity>(nowErr);
            if (Find(now!, newName, context) != null)
                return context.Error<Identity>(new ActionError($"Identity '{newName}' already exists", "DuplicateName", 409));
            var rows = InUse(now!, context);
            var archived = Archived(now!, context);
            if ((Find(rows, oldName) ?? Find(archived, oldName)) is not { } row)
                return context.Error<Identity>(new ActionError($"Identity '{oldName}' not found", "NotFound", 404));
            row.Name = newName;
            var saveResult = await Store(context, now!, rows, archived);
            if (!saveResult.Success) return data.@this<Identity>.From(saveResult);

            if (await At(rows, row, context) == 0) context.App.actor.list.System.Identity = null;
            return context.Ok<Identity>(row);
        });
    }

    public async Task<data.@this<global::app.module.identity.type.list>> List(global::app.actor.context.@this context)
    {
        var (setting, err) = await Setting(context);
        return err != null
            ? context.Error<global::app.module.identity.type.list>(err)
            : context.Ok(setting!.List(context));
    }

    // A private key leaves the app only through a critical action, which asks more than a yes (why, who asked, what was
    // promised) and can block a scam: until there is one, export refuses, and nothing is asked.
    public Task<data.@this<Identity>> Export(Export action)
        => Task.FromResult(action.Context.Error<Identity>(new ActionError(
            "Exporting a private key waits for critical actions, which ask more than a yes before a key leaves the app; until then identity.export refuses.",
            "ExportWaitsForCriticalActions", 403)));

    /// <summary>The identity the app signs as: the first in use in the store of the folder the app sits on; with none, one
    /// made now, its key made and held by the System's identity before its row is saved.</summary>
    async Task<data.@this<Identity>> IIdentity.Default(global::app.actor.context.@this context)
    {
        // what is there answers at once, nothing made
        if (await First(context) is { } first) return first;

        // the default is made once: of two first asks at once, the second waits, finds what the first made, and
        // answers it — never a second identity, which would leave what the first one signed verifying against none
        return await Change(async () =>
        {
            if (await First(context) is { } now) return now;
            var (setting, err) = await Setting(context);
            if (err != null) return context.Error<Identity>(err);

            var made = await Make(context, "default");
            if (await made.Value() is not { } identity) return made;
            return await Take(context, setting!, identity);
        });
    }

    // The app takes its first identity: the System's identity takes it, its key with it, so the rows saved now are signed
    // by it; its key is kept before its row, so a failed save never leaves a default with no key. Not saved: the System
    // drops the identity that took it, so the next ask loads again, and the save's error is the answer.
    private async Task<data.@this<Identity>> Take(global::app.actor.context.@this context, setting.@this setting, Identity identity)
    {
        var system = context.App.actor.list.System;
        system.Identity!.Take(identity);
        var result = await Keep(context, identity);
        if (result.Success) result = await Store(context, setting, [identity], Archived(setting, context));
        if (result.Success) return context.Ok<Identity>(identity);
        system.Identity = null;
        return context.Error<Identity>(result.Error!);
    }

    public async Task<data.@this<global::app.type.item.text.@this>> Key(Identity identity, global::app.actor.context.@this context)
    {
        var keys = await context.App.actor.list.System.Setting.Get<global::app.module.identity.key.setting.@this>();
        // a row read from the store holds what it read until it is asked as text
        var row = keys.Key.Get(identity.PublicKey, context);
        return row != null && await row.Value<global::app.type.item.text.@this>() is { } key
            ? context.Ok(key)
            : context.Error<global::app.type.item.text.@this>(new ActionError(
                $"The identity '{identity.Name}' ({identity.PublicKey}) has no private key in this app: it was kept before keys had a row of their own, or it is another app's. An old .data is deleted, and the app makes its identity again.",
                "NoPrivateKey", 404));
    }

    // --- Internal helpers ---

    // The asking actor's yes to what changes the app's identities — asked every time, the one consent door: an "always"
    // counts for this time alone, nothing of it kept. Null on a yes; else the answer (the denial, or the ask that
    // suspended the goal).
    private async Task<data.@this?> Consent(global::app.actor.context.@this context, string what, string name)
    {
        var actor = context.Actor;
        var request = global::app.type.item.permission.@this.Request(actor, "identity:" + name, global::app.type.item.permission.Verb.write);
        var answer = await actor.Permission.Ask($"Allow {actor.Name} to {what}? (y/n)", request, context,
            _ => Task.FromResult(context.Ok()));
        return answer.Success && !answer.Exits ? null : answer;
    }

    private data.@this<Identity> CannotArchiveDefault(global::app.actor.context.@this context)
        => context.Error<Identity>(new ActionError(
            "Cannot archive the default identity. Set a different default first, or use force.", "CannotArchiveDefault", 400));

    // An identity by its name, in use or archived.
    private async Task<data.@this<Identity>> Load(global::app.actor.context.@this context, string name)
    {
        var (setting, err) = await Setting(context);
        if (err != null) return context.Error<Identity>(err);
        return Find(setting!, name, context) is { } identity
            ? context.Ok<Identity>(identity)
            : context.Error<Identity>(new ActionError($"Identity '{name}' not found", "NotFound", 404));
    }

    // The first identity in use, from the store of the folder the app sits on; null when there is none, or when the stored
    // rows can't be read (the make reads them again and answers why).
    private async Task<data.@this<Identity>?> First(global::app.actor.context.@this context)
    {
        var (setting, err) = await Setting(context);
        if (err != null) return null;
        return InUse(setting!, context) is [var first, ..] ? context.Ok<Identity>(first) : null;
    }

    // The app's own identities are the system actor's: its identity setting, whichever actor asks. Its rows
    // are read first — a read before them would see none and a save would overwrite them; rows that could
    // not be read are the error, never an empty list (a default made then would replace them).
    private async Task<(setting.@this? Setting, global::app.error.@this? Error)> Setting(global::app.actor.context.@this context)
    {
        var system = context.App.actor.list.System.Setting;
        var loaded = await system.Load();
        return loaded.Success ? (await system.Get<setting.@this>(), null) : (null, loaded.Error);
    }

    // The identities in use, the first the default.
    private List<Identity> InUse(setting.@this setting, global::app.actor.context.@this context)
        => Identities(setting.Identity, context);

    // The identities archived.
    private List<Identity> Archived(setting.@this setting, global::app.actor.context.@this context)
        => Identities(setting.Archived, context);

    private List<Identity> Identities(global::app.type.item.list.@this<Identity> list, global::app.actor.context.@this context)
        => [.. list.Items(context).Select(row => row.Peek()).OfType<Identity>()];

    // An identity by its name, whatever its case.
    private Identity? Find(List<Identity> identities, string name)
        => identities.Find(i => string.Equals(i.Name, name, StringComparison.OrdinalIgnoreCase));

    // Where an identity is among the identities, by its own compare; -1 when it is not there.
    private async Task<int> At(List<Identity> identities, Identity identity, global::app.actor.context.@this context)
    {
        for (var at = 0; at < identities.Count; at++)
            if (await identities[at].Compare(identity, context) == global::app.data.Comparison.Equal) return at;
        return -1;
    }

    // An identity by its name, whatever its case, in use or archived.
    private Identity? Find(setting.@this setting, string name, global::app.actor.context.@this context)
        => Find(InUse(setting, context), name) ?? Find(Archived(setting, context), name);

    // Saves the identities as the system actor's identity setting — one row, whole.
    private async Task<data.@this> Store(global::app.actor.context.@this context, setting.@this setting,
        List<Identity> inUse, List<Identity> archived)
    {
        var list = context.App.type.list[typeof(global::app.type.item.list.@this<Identity>)];
        setting.Identity = new global::app.type.item.list.@this<Identity>(inUse, list);
        setting.Archived = new global::app.type.item.list.@this<Identity>(archived, list);
        return await context.App.actor.list.System.Setting.Save(setting);
    }

    // Keeps the identity's private key in the key row, by its public key, beside the keys there.
    private async Task<data.@this> Keep(global::app.actor.context.@this context, Identity identity)
    {
        var key = await identity.Key(context);
        if (!key.Success) return key;
        var system = context.App.actor.list.System.Setting;
        var keys = await system.Get<global::app.module.identity.key.setting.@this>();
        keys.Key = keys.Key.Set(identity.PublicKey, key.Peek());
        return await system.Save(keys);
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

        var now = await (await context.Variable.Get("NowUtc")).Clr<DateTimeOffset>(default);
        var identity = new Identity(name, new global::app.type.item.text.@this(keys!.PrivateKey,
            app.type.list[typeof(global::app.type.item.text.@this)]), app.type.list[typeof(Identity)])
        {
            PublicKey = keys.PublicKey,
            Created = now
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
