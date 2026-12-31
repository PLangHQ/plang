using System.Reflection;

namespace app.module;

/// <summary>
/// One module — "file", "variable", "list": the actions of one kind. An item that is never authored
/// or created from a value (<see cref="Create"/> declines). The app's module (<c>%!app.module%</c>) is an
/// empty one carrying <see cref="list"/> — every loaded module, a plain <c>list&lt;module&gt;</c>, which every
/// module reaches as its own <c>.list</c>; one is picked by name through it (<c>app.module.Get("file")</c>,
/// <c>%!app.module.file%</c>). Navigated by reflection, read by templates through its own doors.
/// </summary>
[global::app.Attributes.PlangType("module")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>,
    global::app.type.item.IMatch<@this>, global::app.type.item.ILoad<@this>, global::app.type.item.property.IOwner,
    global::app.type.item.setting.ISetting<global::app.type.item.setting.module.@this>
{
    /// <summary>What a program adds to the module — kept as long as the module is registered.</summary>
    [Store, global::app.LlmBuilder]
    public global::app.type.item.property.list.@this property { get; }

    /// <summary>A module is registered from its actions' classes, never made from a value.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        if (raw is @this module) return module;
        data.Fail(new global::app.error.@this(
            $"%{data.Name}% holds a {(raw as global::app.type.item.@this)?.Type.Name ?? raw?.GetType().Name ?? "null"} — " +
            "a module is registered from its actions, never made from a value.", "CreateItemDeclined", 400));
        return null;
    }

    /// <summary>A key names this module by its name; case is not the program's to get right.</summary>
    public System.Threading.Tasks.ValueTask<@this?> Match(string key)
        => System.Threading.Tasks.ValueTask.FromResult(string.Equals(Name, key, System.StringComparison.OrdinalIgnoreCase) ? this : null);

    /// <summary>A structure — written through the reflection kind, its [Out]/[Debug] members.</summary>
    public override bool IsLeaf => false;

    // The app's module, which holds every module; null on the app's module itself.
    private readonly @this? _root;
    // Held by the app's module only: the app, the modules, and the lock a registration takes.
    private readonly global::app.@this? _app;
    private readonly layer.@this? _modules;
    private readonly object? _registering;

    /// <summary>The module name — "file", "variable", "list"; empty for the app's module.</summary>
    [Debug, Out, LlmBuilder, Snapshot]
    public string Name { get; }

    /// <summary>The module IS its name in text — so a site composing the qualified form
    /// (<c>$"{action.Module}.{action.Name}"</c>, <c>{{ a.Module }}.{{ a.Name }}</c>) reads
    /// naturally without reaching for <c>.Name</c>.</summary>
    public override string ToString() => Name;

    // The module's actions — ITS OWN storage, filled as each one registers. One map, because the
    // ROLE is decided once, here: an action whose handler is a clause (IClause — on.error, on.cache,
    // on.timeout) is minted as the clause subtype at registration, so "the type IS the role" needs no
    // second home and no flag; a program action is made by its catalog element (Program).
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, global::app.goal.step.action.@this> _action
        = new(System.StringComparer.OrdinalIgnoreCase);

    /// <summary>The code's module — the bottom, holding every module the code ships, born with
    /// <paramref name="app"/>, the app the code is made for, which answers for them.</summary>
    internal @this(global::app.@this app) : base(app.type.list[typeof(@this)])
    {
        Name = "";
        _app = app;
        _modules = new layer.@this(this, app.type.list[typeof(global::app.type.item.list.@this<@this>)]);
        _registering = new object();
        property = new(app.type.list[typeof(global::app.type.item.property.list.@this)]);
        Discover(typeof(@this).Assembly);
    }

    /// <summary>An app's module — a layer of its own over the registry <paramref name="under"/>, which it holds whole as
    /// its list's first row and reads through: a module it reaches is that registry's own object, a module it adds is
    /// its layer's alone, and what the registry it is over loads later is this one's too.</summary>
    internal @this(global::app.@this app, @this under) : base(app.type.list[typeof(@this)])
    {
        Name = "";
        _app = app;
        _modules = new layer.@this(this, app.type.list[typeof(global::app.type.item.list.@this<@this>)]);
        _modules.Add(under._modules!);
        _under = under;
        _registering = new object();
        property = new(app.type.list[typeof(global::app.type.item.property.list.@this)]);
    }

    /// <summary>The module <paramref name="name"/> of the registry <paramref name="root"/>: a layer of its own over the
    /// module of that name the registry it is over answers (<see cref="Under"/>, asked at each read): the actions and
    /// properties it adds are its own, and one it holds none of by a name is the one under's.</summary>
    internal @this(string name, @this root, bool isRow) : base(root.Type)
    {
        Name = name;
        _root = root;
        _isRow = isRow;
        // a layer reads through to the one under at each read; the code's own modules are over nothing, so read through nothing
        property = root._under is null ? new(root.property.Type) : new(root.property.Type, () => Under?.property);
    }

    // Whether this module is a row of its registry's list: one born where the registry under held none of its name. A
    // layer born over one has no row (the row is the one under's), whatever the registry under holds later.
    private readonly bool _isRow;

    // Held by the app's module only: the registry under it. Null for the code's.
    private readonly @this? _under;

    // What this one is a layer over, as it stands: for a module, the module of its name the registry under its own
    // answers now (a layer that registry made later included); for an app's module, the registry under it. Null for one
    // that is no layer.
    private @this? Under => _root is { } root ? root._under?.Named(Name) : _under;

    // Held by the app's module only: every module this registry made, by its name — one it added to the app (a row of
    // its list too) and its layer of one under it (no row: the row is the one under's, read through this name). Replaced
    // whole under the registration lock, read without it.
    private volatile System.Collections.Immutable.ImmutableDictionary<string, @this> _named
        = System.Collections.Immutable.ImmutableDictionary.Create<string, @this>(System.StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether this registry, a layer, holds modules of its own — a module this layer made.</summary>
    internal bool HasOwn => System.Threading.Volatile.Read(ref _own) > 0;

    // How many modules this registry made and holds: changed only by its own two doors, Of and Drop.
    private int _own;

    // The app's module: this one, or the registry holding it.
    internal @this Root => _root ?? this;

    /// <summary>The App this module belongs to — reached through the app's module.</summary>
    internal global::app.@this App => Root._app!;

    /// <summary>Every module the app has loaded — a plain list, the same for every module. Navigated
    /// (<c>%!app.module.list%</c>), never written with a module: every module reaches it.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    [global::app.LlmBuilder]
    public global::app.type.item.list.@this<@this> list => Root._modules!;

    /// <summary>The module <paramref name="name"/> names, by its own <see cref="Match"/>; NotFound when none does. The
    /// answer is born with the asker's <paramref name="context"/>.</summary>
    public async System.Threading.Tasks.ValueTask<global::app.data.@this<@this>> Get(string name, global::app.actor.context.@this context)
    {
        foreach (var module in Modules)
            if (await module.Match(name) is { } match) return context.Ok<@this>(match);
        return global::app.data.@this<@this>.FromError(new global::app.error.@this($"no module '{name}'", "NotFound", 404), context);
    }

    /// <summary>The module a <c>.pr</c> row names — for the readers, which read a synchronous pass; null when the
    /// name isn't one of the app's modules. This registry's own first (its layer of one under it included), else the
    /// registry under's.</summary>
    internal @this? Named(string name)
    {
        var root = Root;
        return root._named.GetValueOrDefault(name) ?? root._under?.Named(name);
    }

    /// <summary>Every module the app has, each as <see cref="Named"/> answers its name: a module this registry holds a
    /// layer of is its layer, in the place of the one under.</summary>
    internal IEnumerable<@this> Modules
    {
        get
        {
            foreach (var module in list.Items())
                yield return Named(module.Name) ?? module;
        }
    }

    /// <summary>Registers an action class for per-call instantiation in the module named <paramref name="module"/>
    /// — in this registry's own module of that name, made the first time an action names it; the module of a registry
    /// under this one is never written.</summary>
    public void Register(string module, string actionName, System.Type type)
    {
        // the same action again is the same answer, whichever registry holds its module
        if (Named(module)?[actionName]?.Class == type) return;
        Of(module).Add(actionName, type);
    }

    /// <summary>Registers every [Action] class under <paramref name="baseNamespace"/> in an assembly — the module is
    /// the namespace segment after it; an action directly in <c>app.module</c> is the app's own, module <c>app</c>
    /// (<c>app.start</c>). The built-ins at birth; an external DLL through <c>module.add</c>.</summary>
    public int Discover(Assembly assembly, string? baseNamespace = null)
    {
        baseNamespace ??= "app.module";
        int count = 0;
        foreach (var type in assembly.GetTypes())
        {
            if (type.IsAbstract || !typeof(ICodeGenerated).IsAssignableFrom(type)) continue;
            if (type.GetCustomAttribute<ActionAttribute>() is not { } attr) continue;
            var module = type.Namespace == baseNamespace ? (baseNamespace == "app.module" ? "app" : null)
                : type.Namespace?.StartsWith(baseNamespace + ".") == true ? type.Namespace[(baseNamespace.Length + 1)..]
                : null;
            if (module is null) continue;
            Register(module, attr.Name ?? type.Name.ToLowerInvariant(), type);
            count++;
        }
        return count;
    }

    // This registry's own module by its name, made when it isn't yet — a module of its own, listed, or a layer over the
    // one a registry under it holds of that name, named but not listed — under the app's module's lock, so parallel
    // registrations reach one module.
    private @this Of(string name)
    {
        var root = Root;
        lock (root._registering!)
        {
            if (root._named.GetValueOrDefault(name) is { } own) return own;
            var born = new @this(name, root, isRow: root._under?.Named(name) is null);
            root._named = root._named.SetItem(name, born);
            if (born._isRow) root._modules!.Add(born);
            System.Threading.Interlocked.Increment(ref root._own);
            return born;
        }
    }

    /// <summary>Takes this module out of the app — emptied too, so anyone still holding it finds no actions. Answers
    /// true when it is taken out, false when the app held it no longer, or the refusal (ModuleShared) when it is the
    /// module of the app this one was made from.</summary>
    public System.Threading.Tasks.ValueTask<data.@this<global::app.type.item.@bool.@this>> Remove(actor.context.@this context)
        => Root.Remove(this, context.App.module, context);

    // One of this registry's modules taken out, asked by `asker`'s registry.
    private System.Threading.Tasks.ValueTask<data.@this<global::app.type.item.@bool.@this>> Remove(@this module, @this asker, actor.context.@this context)
        // the fact itself, not a flag: a change to the asker's own rows it holds, one to a row below it is its origin's
        // to answer
        => ReferenceEquals(this, asker) ? Drop(module, context) : asker.App.origin.Remove(module, context);

    /// <summary>Takes <paramref name="module"/>, one this registry holds, out of it, for every app over it too —
    /// emptied, so anyone still holding it finds no actions. True when it was taken out, false when it was no longer
    /// held. A layer goes from the names alone (it has no row): the module under it is the app's again.</summary>
    internal async System.Threading.Tasks.ValueTask<data.@this<global::app.type.item.@bool.@this>> Drop(@this module, actor.context.@this context)
    {
        lock (_registering!)
        {
            if (!ReferenceEquals(_named.GetValueOrDefault(module.Name), module)) return context.Ok<global::app.type.item.@bool.@this>(false);
            _named = _named.Remove(module.Name);
        }
        // the module's row, found by value (no position: -1); the layer is a structure, changed where it stands
        if (module._isRow) await Root._modules!.Remove(new global::app.data.@this("", module, context: context), -1, context);
        System.Threading.Interlocked.Decrement(ref _own);
        module.Clear();
        return context.Ok<global::app.type.item.@bool.@this>(true);
    }

    /// <summary>Takes one action: its catalog action, born from its class as the subtype the class says it is (a
    /// clause when it is an <see cref="IClause"/>, a loop when it is an <see cref="ILoop"/>, a keep when it is an
    /// <see cref="IKeep"/>), holding the class. The module is the only thing that ever adds to its own contents.</summary>
    internal void Add(string actionName, System.Type clr)
    {
        // The catalog action carries the [Action] cache flag so the teaching template can tag
        // [no-cache] — read off the attribute, its single source, not defaulted.
        var cacheable = clr.GetCustomAttribute<global::app.module.ActionAttribute>()?.Cacheable ?? true;
        var types = App.type.list;
        _action[actionName] =
            typeof(global::app.module.IClause).IsAssignableFrom(clr)
                ? new global::app.goal.step.action.clause.@this(types)
                    { Module = this, Name = actionName, Cacheable = cacheable, Class = clr }
            : typeof(global::app.module.ILoop).IsAssignableFrom(clr)
                ? new global::app.goal.step.action.loop.@this(types)
                    { Module = this, Name = actionName, Cacheable = cacheable, Class = clr }
            : typeof(global::app.module.IKeep).IsAssignableFrom(clr)
                ? new global::app.goal.step.action.keep.@this(types)
                    { Module = this, Name = actionName, Cacheable = cacheable, Class = clr }
            : new global::app.goal.step.action.@this(types)
                { Module = this, Name = actionName, Cacheable = cacheable, Class = clr };
    }

    /// <summary>An event bound on a module runs for the module and for each of its actions (each http action).</summary>
    internal override bool Has(global::app.type.item.@this item) => base.Has(item) || Actions.Contains(item);

    /// <summary>A module stands for each of its actions.</summary>
    internal override bool IsMany => true;

    // The module's actions: its own, then (a layer) those of the module under that none of its own shadows by name.
    private IEnumerable<global::app.goal.step.action.@this> Actions
        => Under is not { } under ? _action.Values : _action.Values.Concat(under.Actions.Where(action => !_action.ContainsKey(action.Name)));

    /// <summary>The module's actions as the NATIVE plang list — step actions and clauses alike (the type
    /// IS the role). Filterable by the list module, renderable by templates.</summary>
    [LlmBuilder]
    public global::app.type.item.list.@this Action
        => new(Actions.Select(a => (object?)a).ToList(), App.type.list["list"]);

    /// <summary>Select one catalog element by action name — a step action or a clause; the type answers
    /// the role. Null when the name isn't in this module (nor, for a layer, in the one under).</summary>
    public global::app.goal.step.action.@this? this[string actionName]
        => _action.TryGetValue(actionName, out var action) ? action : Under?[actionName];

    /// <summary>One step by dot: the module's own members first (<c>.name</c>, <c>.list</c>, <c>.action</c>, …), then
    /// one of its children by name — <c>%!module.file.read%</c> is the catalog action a program binds events on. An
    /// item's inner members are not the module's: <c>%!module.variable%</c> is the variable module. A name none of them
    /// has is one of the module's own nodes: <c>%!db.table%</c>.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
    {
        if (!Declares(key) && Child(key) is { } child) return new global::app.data.@this(key, child, parent: parent);
        var member = await base.Get(parent, key);
        return member.IsInitialized || !member.Success || Node(parent, key) is not { } node ? member
            : new global::app.data.@this(key, node, parent: parent);
    }

    // The node `key` of this module: the collection of a concept of its own, whose class is `<key>.list` beside its actions'
    // classes. Null when it has none, and for the app's module, whose nodes are its modules.
    private global::app.type.item.@this? Node(global::app.data.@this parent, string key)
    {
        if (_root == null || !key.All(char.IsAsciiLetterOrDigit) || Actions.FirstOrDefault(action => action.Class != null)?.Class is not { } action) return null;
        var node = action.Assembly.GetType($"{action.Namespace}.{key.ToLowerInvariant()}.list.this");
        return node == null || !typeof(global::app.type.item.@this).IsAssignableFrom(node) ? null
            : parent.Context.App.type.list[node].Make(this, new global::app.data.@this(key, context: parent.Context)) as global::app.type.item.@this;
    }

    /// <summary>Brackets pick a child by name — <c>%!module["list"]%</c> is the list module, whose name the app's
    /// module's own <c>.list</c> takes.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key, bool isIndex)
        => !isIndex ? await Get(parent, key)
            : Child(key) is { } child ? new global::app.data.@this(key, child, parent: parent) : parent.Context.NotFound(key);

    // One child by name: the app's module holds modules, a module its actions.
    private global::app.type.item.@this? Child(string key) => _root == null ? Named(key) : this[key];

    /// <summary>The child a write further in goes into: for the app's module, its own module of that name — its layer
    /// over the one under, made when it isn't yet — so what is written there is this app's alone, and the module under
    /// never takes it. Any other child is the item's.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Child(global::app.data.@this parent, string key, bool isIndex)
        => _root == null && (isIndex || !Declares(key)) && Named(key) is not null
            ? new global::app.data.@this(key, Of(key), parent: parent)
            : await base.Child(parent, key, isIndex);

    /// <summary>A write of one of this module's members, as any item's. A property a program adds is taken only by a module
    /// of the asker's own app (its registry answers for <c>context.App</c>); a module of the app it was made from, held in
    /// a variable, refuses it (ModuleShared), naming that app: the asker's own is reached at
    /// <c>%!app.module["name"]%</c>.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Set(string key, bool isIndex, object? value,
        global::app.actor.context.@this context)
    {
        if (isIndex || Listed(key, context) is not null || ReferenceEquals(App, context.App))
            return await base.Set(key, isIndex, value, context);
        return context.Error(new global::app.error.@this(
            $"module '{Name}' is the app '{await App.Name(context)}''s, which this app was made from: a property goes on this "
            + $"app's own, %!app.module[\"{Name}\"].{key}%", "ModuleShared", 400));
    }

    // Whether key is one of the module class's own members.
    private bool Declares(string key)
        => GetType().GetProperty(key, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance
            | System.Reflection.BindingFlags.IgnoreCase | System.Reflection.BindingFlags.DeclaredOnly) != null;

    /// <summary>This module's settings — <c>%!app.module["llm"].setting%</c>: its own class, or the options its actions
    /// take.</summary>
    protected override async System.Threading.Tasks.ValueTask<global::app.data.@this?> Setting(global::app.data.@this parent)
        // its own class, as the asker's settings build it; else the options its actions take, read and written through them
        => _root == null ? await base.Setting(parent)
            : await parent.Context.Setting.Get(Address, () => new global::app.type.item.setting.module.@this(Name,
                parent.Context.App.type.list[typeof(global::app.type.item.setting.module.@this)]));

    /// <summary>Where this module's settings are kept — its path through the registry, then <c>.setting</c>
    /// (<c>app.module.llm.setting</c>).</summary>
    internal string Address => $"app.module.{Name}.setting";

    /// <summary>Select the catalog element that holds <paramref name="clr"/> — the module and the name registration
    /// gave the class; the app's module asks each of its modules. Null when no module holds it.</summary>
    internal global::app.goal.step.action.@this? this[System.Type clr]
        => _root == null
            ? Modules.Select(module => module[clr]).FirstOrDefault(action => action != null)
            : Actions.FirstOrDefault(action => action.Class == clr);

    /// <summary>The class that runs one of this module's actions — its catalog action's.</summary>
    internal System.Type? Handler(string actionName) => this[actionName]?.Class;

    /// <summary>The runnable for one of this module's actions, which makes it, born with the run's context.</summary>
    internal ICodeGenerated? Create(string actionName, actor.context.@this context) => this[actionName]?.Create(context);

    internal bool Contains(string actionName) => this[actionName] is not null;

    /// <summary>The names this module answers to — its actions' names.</summary>
    internal IEnumerable<string> ActionNames => Actions.Select(action => action.Name);

    internal int Count => Under is null ? _action.Count : Actions.Count();

    /// <summary>Sheds every action this module owns — a layer its own, never the ones under it. Unregistering a module
    /// must be authoritative even for code already holding the element (a revoked DLL's actions must stop resolving),
    /// and only the module can empty itself.</summary>
    internal void Clear() => _action.Clear();

    /// <summary>Where the modules' teaching markdown lives — <c>/system/modules</c>, resolved through
    /// <c>path.Resolve</c> so every read passes <c>Authorize</c> (FilePath redirects <c>/system/*</c> to the
    /// OS directory when the app root has none).</summary>
    private global::app.type.item.path.@this Teaching
        => global::app.type.item.path.@this.Resolve("/system/modules", App.actor.list.System.Context);

    /// <summary>The module's docs folder — os/system/modules/{Name}; the app's module, which holds every
    /// module and has no name, is the modules folder itself. Its actions reach their own doc files through it.</summary>
    internal global::app.type.item.path.@this Folder => _root is null ? Teaching : Teaching.Combine(Name);

    // A lazy file handle: born unread, content materializes at the Value door (gated path
    // verbs), and an absent file is falsy (existence truthiness), so `{% if module.Description %}`
    // guards presence without reading.
    private global::app.type.item.file.@this? _description;

    /// <summary>The module's description — module.description.md.</summary>
    [LlmBuilder]
    public global::app.type.item.file.@this Description => _description ??= new(Folder.Combine("module.description.md"), App.actor.list.System.Context!);

    private global::app.type.item.file.@this? _notes;

    /// <summary>The module's notes — module.notes.md; falsy when the module has none.</summary>
    [LlmBuilder]
    public global::app.type.item.file.@this Notes => _notes ??= new(Folder.Combine("module.notes.md"), App.actor.list.System.Context!);

    private global::app.type.item.file.@this? _guide;

    /// <summary>The module's guide — module.guide.md: prose for a learner, shown on the module's page and never read by
    /// the builder; falsy when the module has none.</summary>
    [LlmBuilder]
    public global::app.type.item.file.@this Guide => _guide ??= new(Folder.Combine("module.guide.md"), App.actor.list.System.Context!);
}
