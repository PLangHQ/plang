using System.Collections.Concurrent;

namespace app.actor.setting;

/// <summary>
/// Settings, in layers: a class's defaults ← the actor's saved row (the user's, else the system's) ←
/// this run's values (<c>set %!x%</c>, the CLI flags) ← the step's own. Each actor has one
/// (<c>app.actor.list.System.Setting</c>, <c>app.actor.list.User.Setting</c>, the user's falling back to the system's, a
/// sub app's system's to those of the actor that made it) that holds
/// the actor's rows; a context's own layer (<c>context.Setting</c>) chains up to its actor's, so a
/// goal-local value shadows the rest. Each actor's rows are read once, the first time a row is asked for (the app
/// asks at its start, <see cref="Load"/>); after that a setting is built in memory. The rows live in the settings' own store,
/// <c>/.data/setting/data.sqlite</c> — never the app's data — made by the root of the chain.
/// </summary>
public sealed class @this : IDisposable
{
    private readonly @this? _parent;
    private readonly actor.context.@this _context;                  // born-with-context (not-found Data, the store's reach)
    private readonly ConcurrentDictionary<string, data.@this> _values = new(StringComparer.OrdinalIgnoreCase);
    private readonly global::app.actor.@this? _actor;               // an actor's own: the actor whose rows it holds

    // The store's table an actor's own settings keep its rows in (setting.system, setting.user): one row per setting,
    // keyed by its path, which is the row's own name.
    private string Table => $"setting.{_actor!.Name.ToLowerInvariant()}";
    // the actor's saved settings, read once; nothing the read does asks a setting, so every asker awaits the one read
    private readonly Lazy<Task<ConcurrentDictionary<string, data.@this>>>? _items;
    private global::app.error.@this? _unread;                       // why the saved settings could not be read, when they couldn't
    // What this scope built, per settings class, with the version it was built at — read-only by contract (a caller
    // that changes a setting changes its Copy). Read from parallel branches, so concurrent.
    private readonly ConcurrentDictionary<System.Type, (long Version, global::app.type.item.setting.@this Built)> _built = new();
    // The settings' version — held by the root of an app's settings (its system's): any write in the app moves it, so a
    // built setting knows it is stale whichever scope was written.
    private long _version;

    // The root of the app's settings — its system's, whose parent, in a sub app, is the actor's that made it: the scope
    // that holds the version and opens the store. A sub app's write moves its own alone.
    private readonly @this _root;

    // The version of all that answers here: the app's settings', and its maker's, up to the first app. Each only grows, so
    // the sum is the same only while nothing was written.
    private long Version => System.Threading.Volatile.Read(ref _root._version) + (_root._parent?.Version ?? 0);

    // The app's settings changed somewhere: every setting built before this is stale.
    private void Move() => System.Threading.Interlocked.Increment(ref _root._version);

    // The settings' own store — /.data/setting/data.sqlite, in memory while testing, a database of its own — opened by the
    // default store provider, asked by the root of the app's settings at its first use; every layer reaches it through its
    // root.
    private global::app.store.@this Store => _root._store.Value;
    private readonly Lazy<global::app.store.@this> _store;

    // The settings' store's file, under the app's store folder.
    private global::app.type.item.path.@this File => _context.App.filesystem.store.Combine("setting").Combine("data.sqlite");

    /// <summary>A context's layer, chaining up to <paramref name="parent"/>.</summary>
    public @this(actor.context.@this context, @this? parent = null)
    {
        _context = context;
        _parent = parent;
        _root = parent != null && ReferenceEquals(parent._context.App, context.App) ? parent._root : this;
        _store = new(() =>
        {
            var (provider, error) = context.App.Code.Get<global::app.store.code.IStore>();
            if (provider == null) throw new global::app.error.AppException(error!);
            return provider.Open(File,
                context.App.Mode.Value == global::app.Mode.Test,
                context);
        });
    }

    /// <summary>A step's own layer over <paramref name="parent"/>: the options <paramref name="step"/> was named with, at
    /// its path, and only those — an option the step left out reads through to the settings under it. Nothing built
    /// before it is stale (a new layer has built nothing, and the layers under it hold what they held), so it moves no
    /// version.</summary>
    internal @this(actor.context.@this context, @this parent, global::app.type.item.setting.@this step) : this(context, parent)
    {
        foreach (var option in step.Named(context)) _values[$"{step.Path}.{option.Name}"] = option;
    }

    /// <summary>The store the root made lets its database go; one never made holds nothing.</summary>
    public void Dispose()
    {
        if (_store.IsValueCreated) _store.Value.Dispose();
    }

    /// <summary>An actor's own: holds the actor's saved rows, falling back to <paramref name="parent"/> (the system's, for
    /// the user; for the system of a sub app, the actor's that made the app: a setting the sub app hasn't got is its
    /// maker's).</summary>
    public @this(global::app.actor.@this actor, @this? parent) : this(actor.Context, parent)
    {
        _actor = actor;
        _items = new(Read);
    }

    /// <summary>Reads the saved rows of the app's actors up the chain, once — the app does it when it starts; its maker's
    /// are read when a setting asks for them. After it a setting is built in memory. Rows that could not be read are the
    /// error (a setting then builds without them); a save refuses to write over them.</summary>
    public async Task<data.@this> Load()
    {
        for (@this? s = this; s != null && ReferenceEquals(s._root, _root); s = s._parent)
        {
            await s.Items();
            if (s._unread != null) return _context.Error(s._unread);
        }
        return _context.Ok();
    }

    // This actor's saved settings, read once — the one door every reader of them comes through; none for a scope that
    // holds no actor's.
    private ValueTask<ConcurrentDictionary<string, data.@this>?> Items() => _items == null ? default : new(_items.Value!);

    /// <summary>
    /// An action's option as the settings hold it — the action-param seam's rung and
    /// <c>%!llm.query.setting.cache%</c>'s: this run's value (the action's key <c>llm.query.setting.cache</c>,
    /// then the module's <c>llm.setting.cache</c>), the closest scope first; else the saved rows (the action's
    /// row, then the module's own), the user's before the system's. NotFound when none.
    /// </summary>
    public async ValueTask<data.@this> Get(global::app.goal.step.action.@this action, string option)
    {
        // kept by the scope that answers, at the version it was answered at: the same answer while nothing is set, saved
        // or removed anywhere in the chain — read first, so a write while it is worked out leaves it stale, never wrong
        var version = Version;
        var keeper = Keeper;
        var key = (action.Module.Name, action.Name, option);
        if (keeper._options.TryGetValue(key, out var kept) && kept.Version == version) return kept.Answer;
        // worked out by the keeper (the same answer: what lies between is empty), so what it keeps holds the keeper's
        // context, never a goal call's that ends
        // an answer worked out while rows were read is stale already: the read moves the version when it ends
        var answer = await keeper.Answer(action, option);
        keeper._options[key] = (version, answer);
        return answer;
    }

    /// <summary>
    /// A module's option that its actions take, read at the module's own path (<c>%!http.setting.timeout%</c>): this
    /// run's value there, the closest scope first, else the module's saved row; not set when neither — a module holds no
    /// default of its own, each action has its own, read at the action's path. An actor's own module (identity) takes no
    /// run value (<see cref="Under"/>): its options are not set here.
    /// </summary>
    internal async ValueTask<data.@this> Get(global::app.type.item.setting.module.@this module, string option)
    {
        if (Own(module.Path)) return _context.NotFound($"{module.Path}.{option}");
        var setting = await Saved(module.Path);
        if (setting is { Success: false }) return setting;
        var run = Run([$"{module.Path}.{option}"]);
        if (run.IsInitialized) return run;
        if (setting != null && Option(setting, option) is { } entry) return entry;
        return _context.NotFound($"{module.Path}.{option}");
    }

    // The option as the scopes and the saved rows hold it: read at the action's address, then its module's.
    private async ValueTask<data.@this> Answer(global::app.goal.step.action.@this action, string option)
    {
        var address = action.Address;
        var module = action.Module.Address;
        // a saved row that was refused is read by no option: why is the answer, never this run's value or the default
        var saved = await Saved(address);
        if (saved is { Success: false }) return saved;
        var setting = await Saved(module);
        if (setting is { Success: false }) return setting;
        var run = Run([$"{address}.{option}", $"{module}.{option}"]);
        if (run.IsInitialized) return run;
        if (saved != null && Option(saved, option) is { } value) return value;
        if (setting != null && Option(setting, option) is { } entry) return entry;
        return _context.NotFound($"{address}.{option}");
    }

    // Each action's option this scope answered, with the version it was answered at, by its module's name, its own and
    // the option's — the address's parts, nothing built to ask it; bounded by the catalog's options.
    private readonly ConcurrentDictionary<(string Module, string Action, string Option),
        (long Version, data.@this Answer)> _options = new();

    // The scope that answers this one's asks: this, when it holds a run value or an actor's rows; else its parent's — a
    // layer with nothing of its own (a goal call's) reads through to the answer kept there.
    private @this Keeper => _values.IsEmpty && _actor == null && _parent != null ? _parent.Keeper : this;

    // This run's value for the first key that has one, the closest scope first.
    private data.@this Run(string[] keys)
    {
        for (@this? s = this; s != null; s = s._parent)
            foreach (var key in keys)
                if (s._values.TryGetValue(key, out var hit)) return hit;
        return _context.NotFound(keys.Length > 0 ? keys[0] : "setting");
    }

    /// <summary>
    /// This run's value at <paramref name="address"/> in this scope, kept by its address without looking: a setting's
    /// path and then its option (<c>app.channel.setting.format</c>), where the next read of that setting builds it
    /// from. A Data is held whole; null clears it. Checking is the writer's: a step's write goes through its setting
    /// node, the command line through the setting it finds (<see cref="Find"/>, then the setting's own Apply, which
    /// answers where each value is kept).
    /// </summary>
    public data.@this Set(string address, object? value)
    {
        if (value is null) _values.TryRemove(address, out _);
        else _values[address] = value as data.@this ?? new data.@this(address[(address.LastIndexOf('.') + 1)..], value, context: _context);
        Move();
        return value as data.@this ?? _context.Ok();
    }


    /// <summary>
    /// The setting <paramref name="path"/> names: the longest path a setting goes by
    /// (<c>channel.setting.format</c> → <c>app.channel.setting</c>) — a fresh value of it, at its defaults. A path no
    /// setting goes by, or one two settings go by, is refused.
    /// </summary>
    public data.@this<global::app.type.item.setting.@this> Find(string path)
    {
        var answers = _answers ??= Answers();
        for (var end = path.Length; end > 0; end = path.LastIndexOf('.', end - 1))
        {
            if (!answers.TryGetValue(path[..end], out var settings)) continue;
            if (settings.Count > 1)
                return _context.Error<global::app.type.item.setting.@this>(new global::app.error.@this(
                    $"'{path}' names two settings: {string.Join(" and ", settings)} — write the one you mean in full.", "AmbiguousSetting", 400));
            return _context.Ok(Default(settings[0])!);
        }
        return _context.Error<global::app.type.item.setting.@this>(new global::app.error.@this(
            $"'{path}' names no setting — a setting's path is its owner's and then .setting (channel.setting.format).", "UnknownSetting", 400));
    }

    // The settings each path names, as each setting says the paths it goes by — two settings going by one path make
    // it ambiguous.
    private Dictionary<string, List<string>>? _answers;

    private Dictionary<string, List<string>> Answers()
    {
        var answers = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in Classes().Keys)
            foreach (var key in Default(path)!.Paths)
            {
                if (!answers.TryGetValue(key, out var settings)) answers[key] = settings = [];
                settings.Add(path);
            }
        return answers;
    }

    /// <summary>Stores <paramref name="setting"/> as the row, under its own path, of the actor this scope belongs to:
    /// a settings class whole; at an address no class has (an action's settings, a module's with no class of its own),
    /// this run's values there, as a dict of the options set.</summary>
    public async ValueTask<data.@this> Save(global::app.type.item.setting.@this setting)
    {
        var path = setting.Path;
        var owner = Owner;
        // saved settings that could not be read are never written over
        if (await owner.Load() is { Success: false } unread) return unread;
        if (await owner.Items() is not { } items) return owner.Unheld(path);
        global::app.type.item.@this value = Class(path) != null ? setting
            : global::app.type.item.@this.Create(Under(path), _context);
        var signed = await Signed(setting, new data.@this(path, value, context: _context));
        if (signed.Signature == null) return signed;
        var stored = await Store.Set(owner.Table, path, signed);
        if (!stored.Success) return stored;
        items[path] = signed;
        Move();
        return signed;
    }

    // The setting signed by its signer (the one it names, else the app's, its System's), in the view the store writes
    // (the one a read re-hashes it in): the store's write finds it signed. One that couldn't be signed answers why,
    // never saved unsigned.
    private async ValueTask<data.@this> Signed(global::app.type.item.setting.@this setting, data.@this saved)
    {
        if (setting.Signer(_context) is { } signer) return await signer.Sign(saved, global::app.View.Store, null, null, _context, setting.Hashed);
        return await (await _context.App.actor.list.System.Identity(_context))
            .Use(identity => identity.Sign(saved, global::app.View.Store, null, null, _context, setting.Hashed));
    }

    // Why a save or remove can't reach this scope's saved settings: it holds no actor's
    private data.@this Unheld(string path) => _context.Error(new global::app.error.@this(
        $"setting '{path}' can't be saved or removed here: these settings hold no actor's saved settings", "SettingsUnheld", 500));

    /// <summary>Deletes the actor's row for <paramref name="setting"/> — back to the system's row, or the
    /// defaults.</summary>
    public async ValueTask<data.@this> Remove(global::app.type.item.setting.@this setting)
    {
        var path = setting.Path;
        var owner = Owner;
        if (await owner.Load() is { Success: false } unread) return unread;
        if (await owner.Items() is not { } items) return owner.Unheld(path);
        var removed = await Store.Remove(owner.Table, path);
        if (!removed.Success) return removed;
        items.TryRemove(path, out _);
        Move();
        return removed;
    }

    // The actor's own settings this scope chains up to — the one whose rows a save writes.
    private @this Owner
    {
        get
        {
            for (var s = this; s != null; s = s._parent)
                if (s._actor != null) return s;
            throw new InvalidOperationException("these settings belong to no actor — there is no row to save");
        }
    }

    // The saved setting for path, the closest actor first (the user's, then the system's), each actor's read through
    // its door; null when none. An actor's own class reads that actor's alone.
    private async ValueTask<data.@this?> Saved(string path)
    {
        for (@this? s = this; s != null; s = s._parent)
        {
            if (await s.Items() is { } items && items.TryGetValue(path, out var setting)) return setting;
            if (s._actor != null && Own(path)) return null;
        }
        return null;
    }

    // How a refused row at address is set again, as its class's owner allows: an actor's own (an identity, an encryption
    // key) never by a step — it holds the private key, a replacement is a takeover — only by the operator moving the store
    // aside, so a first run makes a new one; any other by a step's set, which saves a new row from its defaults.
    private string Recovery(string address) => Own(address)
        ? $"An app's own identity can't be replaced by a step, and nor can its encryption keys; a .data from before this plang can't be read: move the app's settings store ({File}) aside and run again, and a new identity is made. Keep that store: what its encryption keys closed opens with no other."
        : $"Set it again: a step `set %!{address}.<option>% = …` saves a new row from its defaults.";

    // Whether the class address is kept under is an actor's own — its values come from its actor's own row alone.
    private bool Own(string address) => Of(address) is { } clr && System.Attribute.IsDefined(clr, typeof(global::app.type.item.setting.OwnAttribute));

    // One option of a saved setting: a settings class's (its property), or one an address with no class kept (its entry).
    private data.@this? Option(data.@this setting, string name) => setting.Peek() switch
    {
        global::app.type.item.setting.@this instance when instance.Property(name) is { } option
            => new data.@this(name, option.GetValue(instance), context: _context),
        global::app.type.item.dict.@this options when options.Entries(_context)
                .FirstOrDefault(entry => string.Equals(entry.Name, name, StringComparison.OrdinalIgnoreCase)) is { } entry
            => new data.@this(name, entry.Peek(), context: _context),
        _ => null,
    };

    // The actor's saved settings, read from its own table in the settings' store — each named by its setting's path —
    // each value read through, so a setting builds from them in memory. Nothing here asks a setting (an action started
    // would ask its own), so no ask waits on this read from inside it.
    private async Task<ConcurrentDictionary<string, data.@this>> Read()
    {
        var items = new ConcurrentDictionary<string, data.@this>(StringComparer.OrdinalIgnoreCase);
        // A store that can't open (an unwritable root) answers why, as any unreadable settings do: they are unread,
        // not empty — a save or remove, which needs them, answers why (Load too), and nothing writes over settings
        // that may be there.
        var all = await Store.GetAll<global::app.type.item.@this>(Table);
        if (!all.Success)
        {
            await (_context.App.debug?.Write($"settings: the {_actor.Name} actor's saved settings could not be read — {all.Error?.Message}", _context) ?? Task.CompletedTask);
            _unread = all.Error ?? new global::app.error.@this($"the {_actor.Name} actor's saved settings could not be read", "SettingsUnreadable", 500);
            return items;
        }
        foreach (var setting in (await all.Value())!.Items(_context))
        {
            var address = setting.Name;
            var value = await setting.Value();
            // A setting that could NOT be read — an older shape no reader takes, a signature that can't be checked — is
            // kept WITH why, never silently skipped: held as an error naming it and how it is set again, as its owner
            // allows (Recovery), its read's own error whole as the cause. It is said on the debug channel
            // now, and a read of that setting answers it (loud), not a silent default. One that read to nothing (a null
            // value) is simply absent.
            // A row whose setting is not the class its address names (a row moved from another setting's place) is read
            // as no setting of this address: a reader never answers another type
            var error = setting.Success ? Mismatch(address, value) : setting.Error;
            // An actor's own setting is its owner's code's, saved signed: one without its signature was written below
            // plang, and is refused — held with why, so a read of that setting is loud, never a grant nobody asked for
            if (Own(address) && setting.Success && setting.Signature == null)
            {
                await (_context.App.debug?.Write($"settings: '{address}' is the actor's own and arrived unsigned — refused", _context) ?? Task.CompletedTask);
                items[address] = _context.Error(new global::app.error.@this(
                    $"setting '{address}' is the actor's own and its stored row is not signed — it was written outside plang, and is not read. {Recovery(address)}",
                    "SettingUnsigned", 403));
            }
            // An own setting's read checked the signature it set, in the store's view: one changed after it was signed
            // failed its read, and is refused, held with why — the read's own error
            else if (Own(address) && !setting.Success)
            {
                await (_context.App.debug?.Write($"settings: '{address}' is the actor's own and doesn't verify — refused", _context) ?? Task.CompletedTask);
                items[address] = _context.Error(new global::app.error.@this(
                    $"setting '{address}' is the actor's own and its stored row doesn't verify — it was changed after it was signed, and is not read. {Recovery(address)}",
                    "SettingSignatureInvalid", 403) { list = [setting.Error!] });
            }
            else if (error != null)
            {
                await (_context.App.debug?.Write($"settings: '{address}' could not be read — {error?.Message}", _context) ?? Task.CompletedTask);
                items[address] = _context.Error(new global::app.error.@this(
                    $"setting '{address}' could not be read. {Recovery(address)}",
                    "SettingsUnreadable", 400)
                    { list = error is { } why ? [why] : [] });
            }
            // an own setting is kept as it was read, holding its signature: whose key signed it is asked when the setting
            // is built
            else if (value is { IsNull: false })
                items[address] = Own(address) ? setting : new data.@this(setting.Name, value, setting.Type, context: _context);
        }
        // a setting built before they were read was built without them
        Move();
        return items;
    }

    // Why a row read at address is not that address's setting: the setting it holds says it is kept elsewhere (its Path,
    // the address its class is kept at). Null when it is its own (or holds no setting: an address no class keeps holds
    // what it was given)
    private global::app.error.@this? Mismatch(string address, global::app.type.item.@this? value)
        => value is global::app.type.item.setting.@this setting && !string.Equals(setting.Path, address, StringComparison.OrdinalIgnoreCase)
            ? new global::app.error.@this($"it holds the '{setting.Path}' setting, not the '{address}' setting its place names",
                "TypeMismatch", 400)
            : null;


    /// <summary>
    /// The setting class <typeparamref name="T"/> as this scope sees it — its defaults, the actor's saved row on them
    /// (the user's, else the system's), this run's values on top (<c>await context.Setting.Get&lt;test.setting&gt;()</c>).
    /// Read on its first ask and kept until a setting is written; read-only by contract — a caller that changes one
    /// changes its Copy. A saved row that can't be read is loud.
    /// </summary>
    public async ValueTask<T> Get<T>() where T : global::app.type.item.setting.@this
    {
        // one whose saved row was refused throws why: C# reads it loud, as plang does
        return (T)(await Setting(typeof(T))).Readable;
    }

    /// <summary>The settings <paramref name="host"/> names with <c>ISetting&lt;T&gt;</c> — <c>%!app.goal.list.setting%</c>,
    /// <c>%!app.type.size.setting%</c> — or <paramref name="host"/>'s own, when it is a settings class; null when it
    /// names none. What a value, a type, a host or a concept answers its settings through, by its class.</summary>
    public async ValueTask<data.@this?> Get(System.Type host)
    {
        // the class it names (its code's fact), when that class is kept at an address of its own; one whose settings
        // are made per owner (a module's, an action's, a value's by its class) answers them itself
        Classes();
        var @class = _addressed!.ContainsKey(host) ? host : _context.App.type.list.code[host].Setting;
        return @class is not null && _addressed.TryGetValue(@class, out var address) ? await Get(address) : null;
    }

    /// <summary>The settings at <paramref name="address"/> as this scope sees them: the settings class kept there, as this
    /// scope builds it, else the setting <paramref name="options"/> makes (an action's options, a module's), made only
    /// then — what an owner answers <c>%!llm.query.setting%</c> with.</summary>
    public async ValueTask<data.@this> Get(string address, Func<global::app.type.item.setting.@this> options)
        => Class(address) != null ? await Get(address) : new data.@this(address, options(), context: _context);

    /// <summary>The setting at <paramref name="address"/> as this scope sees it (<c>%!app.test.setting%</c>); NotFound when
    /// no settings class has that address, the error when a value its options can't take is held.</summary>
    public async ValueTask<data.@this> Get(string address)
    {
        if (Class(address) is not { } @class) return _context.NotFound(address);
        try { return new data.@this(address, await Setting(@class), context: _context); }
        catch (global::app.error.AppException ex) { return _context.Error(ex.Error); }
    }

    // The setting of the class, made once per version: after the rows are read, a read is a lookup until a setting is
    // written somewhere (its address is looked up only then). A refused saved row makes it the refused setting.
    private async ValueTask<global::app.type.item.setting.@this> Setting(System.Type @class)
    {
        // the rows first: a build is kept at the version after they are read
        for (@this? s = this; s != null; s = s._parent) await s.Items();
        var version = Version;
        if (_built.TryGetValue(@class, out var entry) && entry.Version == version) return entry.Built;
        var address = Address(@class);
        var setting = await Build(address);
        // an own row signed by a key that is not the app's (a store shipped with a cloned app) is refused, loud — as an
        // unsigned one is; so is one that asserts a contract, which is for something else
        if (Own(address) && (await Saved(address))?.Signature?.First is { } signature
            && (!await signature.Asserts(null, _context) || !await setting.IsOwn(signature, _context)))
            throw new global::app.error.AppException(new global::app.error.@this(
                $"setting '{address}' is the actor's own and its stored row is signed by a key that is not this app's identity — it was not written by this app, and is not read",
                "SettingForeign", 403));
        _built[@class] = (version, setting);
        return setting;
    }

    // The setting at path as this scope sees it: the class's defaults ← the saved row ← this run's values. A saved row
    // that could NOT be read (it doesn't verify, an older shape) is never read: the answer is the refused setting, its
    // defaults and why — every read of it answers why, a write saves a new row in the refused one's place.
    private async ValueTask<global::app.type.item.setting.@this> Build(string path)
    {
        var instance = Default(path) ?? throw new KeyNotFoundException($"'{path}' names no setting class.");
        var saved = await Saved(path);
        if (saved is { Success: false, Error: { } unreadable })
            return new global::app.type.item.setting.refused(unreadable, instance);
        // the saved row's options, an owned setting copied — this run's values below never reach the row
        if (saved?.Peek() is global::app.type.item.setting.@this setting)
            foreach (var option in setting.Options)
                option.SetValue(instance, option.GetValue(setting) is global::app.type.item.setting.@this owned ? owned.Copy() : option.GetValue(setting));
        // this run's values for its own options — a longer path under it (llm.query.cache under llm)
        // is another setting's
        var values = Under(path).Where(kv => instance.Property(kv.Key) != null).ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase);
        var applied = instance.Apply(values, _context);
        if (!applied.Success) throw new global::app.error.AppException(applied.Error!);
        return instance;
    }

    // The settings classes by address, from actor/setting's own index over the settings types (actor/setting owns
    // the address keys, the type list owns the names — a settings class's name is its namespace, its address its path,
    // and they differ). Built once from the app's types, each class made once here.
    private System.Collections.Generic.Dictionary<string, System.Type>? _classes;
    private System.Type? Class(string address) => Classes().GetValueOrDefault(address);

    /// <summary>The settings class <paramref name="address"/> is kept under — the class's own address or one of its
    /// options' (<c>app.debug.setting.goal</c> → debug's); null when no class keeps it.</summary>
    public System.Type? Of(string address)
    {
        for (var end = address.Length; end > 0; end = address.LastIndexOf('.', end - 1))
            if (Class(address[..end]) is { } @class) return @class;
        return null;
    }

    /// <summary>Where the settings class <paramref name="class"/> is kept (<c>app.call.setting</c>), or one of its options
    /// (<c>app.call.setting.timing</c>) — known without making one. A class that is no settings class is a program's
    /// mistake.</summary>
    public string Address(System.Type @class, string? option = null)
    {
        Classes();
        var address = _addressed!.GetValueOrDefault(@class)
            ?? throw new InvalidOperationException($"{@class.FullName} is not a settings class");
        return option == null ? address : $"{address}.{option}";
    }

    private System.Collections.Generic.Dictionary<string, System.Type> Classes()
    {
        if (_classes != null) return _classes;
        var classes = new System.Collections.Generic.Dictionary<string, System.Type>(System.StringComparer.OrdinalIgnoreCase);
        // each class of options the types hold, by the path its facts say it is read by (once per code, not an
        // instance made to ask it)
        foreach (var type in _context.App.type.list.Items())
            if (type.ClrType is { } clr && typeof(global::app.type.item.setting.@this).IsAssignableFrom(clr)
                && clr != typeof(global::app.type.item.setting.@this) && !clr.IsAbstract
                && clr.GetConstructor(new[] { typeof(global::app.type.@this) }) != null)
                classes[type.Facts(clr).Path] = clr;
        var addressed = new System.Collections.Generic.Dictionary<System.Type, string>();
        foreach (var (path, clr) in classes) addressed.TryAdd(clr, path);
        _addressed = addressed;
        return _classes = classes;
    }

    // Each class kept at an address, by its class: made with the index, read whichever way is asked.
    private System.Collections.Generic.Dictionary<System.Type, string>? _addressed;

    /// <summary>The settings class <paramref name="path"/> names, at its defaults (the empty lists the one apply walk
    /// gives a member left out); null when no class names it. Stores no context (Rows takes the asker's). What the
    /// build's step scope teaches from (its Path and its Rows), and what each setting here is built on.</summary>
    public global::app.type.item.setting.@this? Default(string path)
    {
        if (Class(path) is not { } clr) return null;
        var setting = (global::app.type.item.setting.@this)System.Activator.CreateInstance(clr, _context.App.type.list[clr])!;
        setting.Apply(new Dictionary<string, object?>(), _context);
        return setting;
    }

    // This run's values under path, the closest scope winning, as the options they set — a key deeper than
    // an option (path.llm.system) nests under it. A node set both as a whole and by its members (diff = true,
    // diff.deep = true) keeps its own value as its enabled. An actor's own class takes none: its row is all it holds.
    private Dictionary<string, object?> Under(string path)
    {
        var under = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        if (Own(path)) return under;
        var prefix = path + ".";
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        const string enabled = "enabled";
        for (@this? s = this; s != null; s = s._parent)
            foreach (var (key, value) in s._values)
            {
                if (!key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || !seen.Add(key)) continue;
                var at = under;
                var names = key[prefix.Length..].Split('.');
                for (var i = 0; i < names.Length - 1; i++)
                {
                    if (!at.TryGetValue(names[i], out var inner) || inner is not Dictionary<string, object?> deeper)
                    {
                        deeper = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                        if (inner != null) deeper[enabled] = inner;
                        at[names[i]] = deeper;
                    }
                    at = deeper;
                }
                if (at.TryGetValue(names[^1], out var node) && node is Dictionary<string, object?> members)
                    members.TryAdd(enabled, value.Peek());
                else at.TryAdd(names[^1], value.Peek());
            }
        return under;
    }

    /// <summary>An independent copy of this level; keeps the same parent link + context.</summary>
    public @this Clone()
    {
        var clone = new @this(_context, _parent);
        foreach (var kvp in _values) clone._values[kvp.Key] = kvp.Value;
        return clone;
    }
}
