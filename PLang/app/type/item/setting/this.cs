namespace app.type.item.setting;

/// <summary>
/// A setting — what an owner lets be set: a class of options (its public settable properties) whose
/// initializers are the defaults (<c>app.goal.list.setting</c>'s <c>Os</c>, llm's <c>Cache</c>). Each class
/// is a kind of this type, named by its path — the path a program reads it by, its owner's then
/// <c>.setting</c>: its namespace (<c>%!app.goal.list.setting%</c>), a module's read from the module
/// (<c>app.module.llm.setting</c> → <c>llm.setting</c>, <c>%!llm.setting.cache%</c>). A bare setting is a
/// node — the settings of a module or an action with no class of its own (<c>%!llm.query.setting%</c>). The
/// asker's settings build one, the saved row and this run's values on it.
/// </summary>
[global::app.Attributes.PlangType("setting")]
public class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>A node: the path it stands for, born holding <paramref name="type"/> — the app's, handed in by its
    /// maker.</summary>
    public @this(string path, global::app.type.@this type)
        : base(type) => Path = path;

    /// <summary>A class of options, born holding its type (the app's list hands it its own class's type). Its path is
    /// its namespace — a module's read from the module, so <c>app.module.llm.setting</c> is <c>llm.setting</c>; a
    /// type's read where types are, at <c>app.type</c>, so <c>app.type.item.size.setting</c> is
    /// <c>app.type.size.setting</c>. A class declared inside what it configures (an action's:
    /// <c>app.module.llm.decider.setting</c>, the action being a class) is read the same way, through its owner:
    /// <c>llm.decider.setting</c>.</summary>
    protected @this(global::app.type.@this type) : base(type)
        // as the code's facts say it, once per code; a type that is its identity alone reads the class's own
        => Path = type.Facts(GetType()).Path;

    /// <summary>The path this setting is read by — <c>%!app.goal.list.setting%</c> is <c>app.goal.list.setting</c>,
    /// <c>%!llm.setting%</c> is <c>llm.setting</c>. Its identity, not one of its options: it is not written with them.</summary>
    public string Path { get; }

    /// <summary>Whether this setting is on — every setting node answers it, so any switch reads the same way
    /// (<c>%!signing.verify.setting.freshness.check.enabled%</c>) and can grow members without a rename. A node read
    /// as a bool is this; a bool written onto a node is this.</summary>
    [Out, Store] public global::app.type.item.@bool.@this Enabled { get => Readable._enabled; set => _enabled = value; }
    private global::app.type.item.@bool.@this _enabled = true;

    /// <summary>This setting as it is read — what whether it is on and its rows answer from: itself. One whose saved
    /// row was refused answers why instead (<see cref="refused"/>).</summary>
    internal virtual @this Readable => this;

    /// <summary>Whether this setting is off — what <see cref="Enabled"/> is not.</summary>
    public global::app.type.item.@bool.@this Disabled => !Enabled.Value;

    /// <summary>A setting node read as a bool is whether it is on.</summary>
    public override bool IsTruthy() => Enabled.Value;

    /// <summary>A setting is its own stored record read back into its class: a new one of the
    /// class the declaration names, each of its options taken from the record. A stored row of an older shape — not
    /// this class's record — is <c>SettingsUnreadable</c>: pre-1.0 there is no reader for it, so the settings refuse
    /// the row (<see cref="refused"/>). A setting is itself, opened as it says (<see cref="Opened"/>).</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        if (raw is @this setting) return setting.Opened(data);
        if (raw is global::app.type.item.dict.@this record
            && type?.ClrType is { IsAbstract: false } clr && typeof(@this).IsAssignableFrom(clr)
            && clr != typeof(@this))
        {
            var instance = (@this)System.Activator.CreateInstance(clr, data.Context.App.type.list[clr])!;
            // each option the record holds, read through the option's own type in Apply (the convert walk the
            // CLI flags take); a field that is no option of this class (the base's Enabled, a dropped option) is
            // not applied — the class takes only its own.
            var options = new Dictionary<string, object?>(System.StringComparer.OrdinalIgnoreCase);
            foreach (var entry in record.Entries(data.Context))
                if (instance.Property(entry.Name) is not null) options[entry.Name] = entry.Peek();
            var applied = instance.Apply(options, data.Context);
            if (applied.Success) return instance;
            data.Fail(Unreadable(instance.Path, applied.Error));
            return null;
        }
        if (raw is global::app.type.item.dict.@this)
        {
            // a record declared the base setting with a kind is an older-shape row ({setting, kind: <path>}),
            // whose key is the path its kind names — no reader for it pre-1.0, so it is fixed by hand (loud)
            if (type?.kind is { IsEmpty: false } k) { data.Fail(Unreadable(k.Name, null)); return null; }
            // a bare base setting (a node — a module/action with no class of its own) is not made FROM a record,
            // so it declines with no error of its own. A saved one never comes here: the setting's own reader reads it as
            // not there.
            return null;
        }
        data.Fail(new global::app.error.@this(
            $"%{data.Name}% holds a {(raw as global::app.type.item.@this)?.Type.Name ?? raw?.GetType().Name ?? "null"} — " +
            "a setting is read as %!path% from its own stored record.", "CreateItemDeclined", 400));
        return null;
    }

    // A stored row that doesn't read back into its class — named by its key; how it is set again is the settings' answer,
    // which hold this as the cause.
    private static global::app.error.@this Unreadable(string key, global::app.error.@this? cause)
        => new($"setting '{key}' was saved in an older shape and can't be read",
            "SettingsUnreadable", 400) { list = cause is { } c ? new() { c } : new() };


    /// <summary>A structure — written through the reflection kind, its [Out] members.</summary>
    public override bool IsLeaf => false;

    /// <summary>This setting opened as a setting by <paramref name="data"/>: itself. One whose saved row was refused
    /// answers why instead (<see cref="refused"/>).</summary>
    internal virtual @this? Opened(global::app.data.@this data) => this;

    /// <summary>One step down: an option of this class (<c>.os</c>), else what this setting answers next
    /// (<see cref="Next"/>).</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
    {
        // a setting answers its own identity — its address and its type (whose word and description teach it) — beside
        // its options
        if (key.Equals(nameof(Path), System.StringComparison.OrdinalIgnoreCase))
            return new global::app.data.@this(key, new global::app.type.item.text.@this(Path,
                parent.Context.App.type.list[typeof(global::app.type.item.text.@this)]), parent: parent);
        if (key.Equals(nameof(Type), System.StringComparison.OrdinalIgnoreCase))
            return new global::app.data.@this(key, Type, parent: parent);
        if ((Property(key) ?? Switch(key)) is { } option)
            return new global::app.data.@this(key, option.GetValue(this), parent: parent);
        return await Next(parent, key);
    }

    // enabled and disabled — what every setting node answers, beside its options
    private System.Reflection.PropertyInfo? Switch(string key)
        => key.Equals(nameof(Enabled), System.StringComparison.OrdinalIgnoreCase) || key.Equals(nameof(Disabled), System.StringComparison.OrdinalIgnoreCase)
            ? typeof(@this).GetProperty(key, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.IgnoreCase)
            : null;

    /// <summary>What a key that isn't one of this class's options names — an action's settings answer its
    /// options (<c>%!llm.query.setting.cache%</c>); a class has nothing past its options but what it takes beside
    /// them (<see cref="IsOption"/>), so any other key is refused (<see cref="Unknown"/>).</summary>
    protected virtual System.Threading.Tasks.ValueTask<global::app.data.@this> Next(global::app.data.@this parent, string key)
        => IsOption(key, parent.Context)
            ? Option(parent, key)
            : System.Threading.Tasks.ValueTask.FromResult(parent.Context.Error(Unknown(key, parent.Context)));

    /// <summary>An option this setting takes beside its class's, as the asker's settings hold it: not set. A module's
    /// settings read one an action of the module takes at the module's path.</summary>
    internal virtual System.Threading.Tasks.ValueTask<global::app.data.@this> Option(global::app.data.@this parent, string key)
        => System.Threading.Tasks.ValueTask.FromResult(parent.Context.NotFound(key));

    /// <summary>Whether <paramref name="key"/> is an option this setting takes (<see cref="Names"/>).</summary>
    internal bool IsOption(string key, global::app.actor.context.@this context)
        => Names(context).Contains(key, System.StringComparer.OrdinalIgnoreCase);

    /// <summary>The names of the options this setting takes: its class's. An action's settings take the action's; a
    /// module's, its class's and any its actions take — in the asker's app.</summary>
    internal virtual IEnumerable<string> Names(global::app.actor.context.@this context) => Options.Select(option => option.Name);

    /// <summary>What a read or write of a key that is no option of this setting answers: <c>SettingUnknown</c>, naming
    /// the options it takes (<see cref="Names"/>) as a <c>%!path%</c> writes them (<c>model</c>) — a misspelled option
    /// is never a value of its own.</summary>
    internal global::app.error.@this Unknown(string key, global::app.actor.context.@this context)
    {
        var names = Names(context).Select(name => char.ToLowerInvariant(name[0]) + name[1..]).Distinct().ToList();
        return new($"setting '{Path}' has no option '{key}' — " + (names.Count == 0 ? "it takes none" : "its options: " + string.Join(", ", names)),
            "SettingUnknown", 400);
    }

    /// <summary>What a step's write, save or remove of this setting is denied with, when its class is an actor's own
    /// (<see cref="OwnAttribute"/>): only its owner's code writes its row — a permission is given through `give permission`, an
    /// identity changes through the identity actions, an encryption key through the key actions. Null for any other
    /// setting.</summary>
    internal global::app.error.@this? Refusal => System.Attribute.IsDefined(GetType(), typeof(OwnAttribute))
        ? new($"'{Path}' is the actor's own: no step writes, saves or removes it — a permission is given through `give permission`; an identity changes through the identity actions; an encryption key through the key actions.",
            "PermissionDenied", 403)
        : null;

    /// <summary>Whether a saved row of this setting signed by <paramref name="signature"/> is the app's own — signed by
    /// one of the app's identities, in use or archived (archived means it no longer signs, not that it was never the
    /// app's). A row signed by any other key (a store shipped with a cloned app) verifies against the key it carries, and
    /// is not the app's.</summary>
    internal virtual async System.Threading.Tasks.ValueTask<bool> IsOwn(global::app.type.item.signature.@this signature,
        global::app.actor.context.@this context)
    {
        var (provider, missing) = context.App.Code.Get<global::app.module.identity.code.IIdentity>();
        if (provider == null) throw new global::app.error.AppException(missing!);
        var listed = await provider.List(context);
        if (await listed.Value() is not { } identities)
            throw new global::app.error.AppException(listed.Error ?? new global::app.error.@this(
                "the app's identities were asked for and none were given, so nothing says whose signature this is", "IdentitiesMissing", 500));
        return (await identities.Contains(signature.Identity, context)).Value
               || (await identities.Archived.Contains(signature.Identity, context)).Value;
    }

    /// <summary>Who signs this setting's saved row, when it has a signer of its own; none, the app's identity.</summary>
    internal virtual global::app.module.identity.Identity? Signer(global::app.actor.context.@this context) => null;

    /// <summary>The kind of hash this setting's saved row is signed with, when it says one itself; none, the app's
    /// signing setting's.</summary>
    internal virtual global::app.module.crypto.type.hash.kind.@this? Hashed => null;

    /// <summary>Writes an option for this run: the value lands in the writer's settings under this class's
    /// path (<c>set %!app.goal.list.setting.os% = true</c> → <c>app.goal.list.setting.os</c>), where the next read
    /// builds it from. A setting is an address, not a value: its answer is where the rebuild stops, not the value
    /// written — this setting, the same instance its parent's slot holds, so the parent's Data takes no new value
    /// (<c>data.Set</c> rebinds only to another instance) and a write through a path ends there (the setting it was read
    /// from holds it still). The option is checked on a copy first (<see cref="With"/>), so a value it can't take is
    /// refused before this run holds it. An actor's own setting is denied (<see cref="Refusal"/>).</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Set(string key, bool isIndex,
        object? value, global::app.actor.context.@this context)
    {
        if (Refusal is { } refused) return context.Error(refused);
        var with = await With(key, value, context);
        if (!with.Success) return with;
        var raw = value is global::app.data.@this given ? await given.Value() : value;
        if (Nested(key, raw, context) is not { } members) await Write(key, value, context);
        else
        {
            var leaves = Leaves($"{Path}.{key}", members, new global::app.type.item.dict.@this(context.App.type.list[typeof(global::app.type.item.dict.@this)]));
            foreach (var leaf in leaves.Entries(context)) context.Setting.Set(leaf.Name, leaf);
        }
        return context.Ok(this);
    }

    /// <summary>This setting with <paramref name="key"/> set to <paramref name="value"/>: a copy, through the one convert
    /// walk (a choice from its text) — nothing of this run is written. A key that is no option, or a value the option
    /// can't take, is the error.</summary>
    internal async System.Threading.Tasks.ValueTask<global::app.data.@this> With(string key, object? value,
        global::app.actor.context.@this context)
    {
        if (Property(key) == null && Switch(key)?.SetMethod == null) return context.Error(Unknown(key, context));
        var raw = value is global::app.data.@this given ? await given.Value() : value;
        var setting = Copy();
        var applied = setting.Apply(new Dictionary<string, object?>(System.StringComparer.OrdinalIgnoreCase) { [key] = Nested(key, raw, context) ?? raw }, context);
        return applied.Success ? context.Ok(setting) : context.Error(applied.Error!);
    }

    // An option that holds members (debug's length, a setting of its own) takes a dict as them: the convert walk reads
    // them as the CLR shape it descends, and each is kept at its own address; a dict option (an environment) is a value,
    // and so is any other — null.
    private IDictionary<string, object?>? Nested(string key, object? raw, global::app.actor.context.@this context)
        => Property(key)?.PropertyType is { } type && (IsComposite(type) || typeof(@this).IsAssignableFrom(type))
           && raw is global::app.type.item.dict.@this nested
            ? nested.Clr(typeof(object), context) as IDictionary<string, object?>
            : null;

    /// <summary>Writes this setting whole for this run (<c>set %!app.test.setting% = {"format": "junit"}</c>): each entry of
    /// <paramref name="value"/> is one of its options, written through <see cref="Set(string, bool, object?, global::app.actor.context.@this)"/>,
    /// all or none — each is written first where nothing keeps it (a context of its own, let go), and the first refused
    /// is the answer with nothing written. A value that holds no options is refused.</summary>
    internal async System.Threading.Tasks.ValueTask<global::app.data.@this> Set(object? value, global::app.actor.context.@this context)
    {
        var given = value is global::app.data.@this data ? await data.Value() : value;
        if (given is not global::app.type.item.dict.@this options)
            return context.Error(new global::app.error.@this(
                $"'{Path}' is a setting: give it its options, {{\"option\": value}}, or name one ({Path}.<option>).",
                "TypeConversionFailed", 400));
        var entries = options.Entries(context).ToList();
        using (var trial = context.Child(context.Actor!, context.CancellationToken))
            foreach (var option in entries)
                if (await Set(option.Name, false, option, trial) is { Success: false } refused) return context.Error(refused.Error!);
        global::app.data.@this written = context.Ok(this);
        foreach (var option in entries)
        {
            written = await Set(option.Name, false, option, context);
            if (!written.Success) return written;
        }
        return written;
    }

    /// <summary>This run's value for <paramref name="key"/> under this setting's path, in the writer's
    /// settings. The value is read now — a setting is built from this run's values in memory — and
    /// goes in whole.</summary>
    protected async System.Threading.Tasks.ValueTask Write(string key, object? value, global::app.actor.context.@this context)
    {
        var data = value as global::app.data.@this ?? new global::app.data.@this(key, value, context: context);
        await data.Value();
        context.Setting.Set($"{Path}.{key}", data);
    }

    /// <summary>
    /// Takes raw <paramref name="values"/> into this setting's options — the one convert walk this run's
    /// values, a saved row's options and a call's own go through. Each leaf converts through the plang
    /// catalog; a nested dict onto an owned composite descends field by field, making the child when
    /// absent. A key that is no option, or a value its option can't take, is the error.
    /// </summary>
    public global::app.data.@this Apply(IDictionary<string, object?> values, global::app.actor.context.@this context)
    {
        foreach (var key in values.Keys) (_named ??= new(System.StringComparer.OrdinalIgnoreCase)).Add(key);
        return Apply(this, values, context);
    }

    /// <summary>The options this setting was given by name, each with its value, for <paramref name="context"/> — what its
    /// record or its apply named, never one it holds only as its default: what a step's own layer lays over the settings
    /// under it. Top-level keys only: a composite option named (or named into) is laid whole.</summary>
    internal IEnumerable<global::app.data.@this> Named(global::app.actor.context.@this context)
    {
        foreach (var name in _named ?? [])
            if (Property(name) is { } option)
                yield return new global::app.data.@this(name, option.GetValue(this), context: context);
    }
    private HashSet<string>? _named;

    private global::app.data.@this Apply(object node, IDictionary<string, object?> values, global::app.actor.context.@this context)
    {
        foreach (var kvp in values)
        {
            var prop = node.GetType().GetProperty(kvp.Key,
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.IgnoreCase);
            if (prop?.SetMethod?.IsPublic != true)
                return context.Error(node is @this setting ? setting.Unknown(kvp.Key, context) : new global::app.error.@this(
                    $"setting '{context.App.type.list[node.GetType()].Name}' has no option '{kvp.Key}'", "SettingUnknown", 400));

            if (kvp.Value is IDictionary<string, object?> sub && IsComposite(prop.PropertyType))
            {
                var child = prop.GetValue(node) ?? Construct(prop.PropertyType, context);
                var r = Apply(child, sub, context);
                if (!r.Success) return r;
                prop.SetValue(node, child);
            }
            else if (typeof(@this).IsAssignableFrom(prop.PropertyType))
            {
                // a setting node takes a bool — whether it is on — or its members; anything else is refused
                if (global::app.type.item.@this.Create(kvp.Value, context) is not global::app.type.item.@bool.@this on)
                    return context.Error(new global::app.error.@this(
                        $"setting '{kvp.Key}' is a switch: write true or false, or set its members", "TypeConversionFailed", 400));
                var child = (@this)(prop.GetValue(node) ?? Construct(prop.PropertyType, context));
                child.Enabled = on;
                prop.SetValue(node, child);
            }
            else
            {
                // Lift the raw setting to its plang value. A setting's option is a plang type (a native
                // list<path>, a number) and stores the plang value directly; it holds lazy and
                // materializes at the consumer's door (row.Value<path>()).
                object? val;
                try
                {
                    var item = global::app.type.item.@this.Create(kvp.Value, context);
                    // a slot the born value doesn't fit (a choice from its text, a list<path> from a list) is
                    // made by the slot's own type, through the type door; one it refuses with why (a culture no one
                    // has) is the answer
                    if (!prop.PropertyType.IsInstanceOfType(item))
                    {
                        var asked = new global::app.data.@this(kvp.Key, context: context);
                        if (context.App.type.list[prop.PropertyType].Make(kvp.Value, asked) is { } value
                            && prop.PropertyType.IsInstanceOfType(value))
                            item = value;
                        else if (!asked.Success)
                            return context.Error(asked.Error!);
                    }
                    // a list whose element is itself a closed type (list<choice<visibility>>) the type door can't
                    // close yet — its element kind names no single type — is re-tagged by its CLR form
                    val = prop.PropertyType.IsInstanceOfType(item) ? item : item.Clr(prop.PropertyType, context);
                }
                catch (System.Exception ex) when (ex is System.InvalidCastException or System.FormatException
                    or System.OverflowException or System.NotSupportedException)
                {
                    return context.Error(new global::app.error.@this(
                        $"setting '{kvp.Key}' cannot bind to {prop.PropertyType.Name}: {ex.Message}",
                        "TypeConversionFailed", 400) { Exception = ex });
                }
                prop.SetValue(node, val);
            }
        }
        return Fill(node, context);
    }

    // A member the values leave out holds its declared default, made by its type from the app ([Default("iec")] is
    // the app's iec); one that can't be null and declares none holds the empty value its own class is born as,
    // holding the app's type for it: an empty list or dict, a nested setting at its defaults, the machine's culture
    // — which members those are, their defaults and their empty constructors, is the class's, read once per code
    private global::app.data.@this Fill(object node, global::app.actor.context.@this context)
    {
        foreach (var (member, @default, empty) in Type.Facts(node.GetType()).Defaults)
        {
            if (member.GetValue(node) != null) continue;
            if (@default != null)
            {
                var asked = new global::app.data.@this(member.Name, context: context);
                if (context.App.type.list[member.PropertyType].Make(@default.Value, asked) is { } value
                    && member.PropertyType.IsInstanceOfType(value))
                    member.SetValue(node, value);
                else
                    return context.Error(asked.Error ?? new global::app.error.@this(
                        $"setting '{member.Name}' declares a default its {member.PropertyType.Name} cannot be made from: {@default.Value}",
                        "TypeConversionFailed", 400));
            }
            else if (empty.Value is { } constructor)
            {
                var born = constructor.Invoke([context.App.type.list[member.PropertyType]]);
                if (born is @this && Fill(born, context) is { Success: false } refused) return refused;
                member.SetValue(node, born);
            }
        }
        return context.Ok();
    }

    // A class with public setters that isn't a plang leaf (string/primitive/enum/collection) — the walk
    // descends into it.
    private bool IsComposite(System.Type t)
    {
        var u = System.Nullable.GetUnderlyingType(t) ?? t;
        if (u.IsPrimitive || u.IsEnum || u == typeof(string) || u == typeof(decimal)) return false;
        if (typeof(System.Collections.IEnumerable).IsAssignableFrom(u)) return false;
        if (!u.IsClass) return false;
        foreach (var p in u.GetProperties())
            if (p.SetMethod?.IsPublic == true) return true;
        return false;
    }

    // A composite the walk found null, born holding the app's type for its class.
    private object Construct(System.Type t, global::app.actor.context.@this context)
        => System.Activator.CreateInstance(t, context.App.type.list[t])!;

    /// <summary>The property of the option named <paramref name="key"/> — a public settable property this class
    /// declares (the base's own members are not options); null when there is none.</summary>
    internal System.Reflection.PropertyInfo? Property(string key)
        => Options.FirstOrDefault(o => string.Equals(o.Name, key, System.StringComparison.OrdinalIgnoreCase));

    /// <summary>The paths this setting goes by — its class's (<see cref="global::app.type.list.@this.Class.Paths"/>): its
    /// own, it without <c>app.</c>, and a module's by its module's name alone.</summary>
    public IEnumerable<string> Paths => Type.Facts(GetType()).Paths;

    // values with each leaf of options, at its address under address (diff.deep → app.call.setting.diff.deep).
    private global::app.type.item.dict.@this Leaves(string address, IDictionary<string, object?> options, global::app.type.item.dict.@this values)
    {
        foreach (var (key, value) in options)
            values = value is IDictionary<string, object?> nested ? Leaves($"{address}.{key}", nested, values) : values.Set($"{address}.{key}", value);
        return values;
    }

    /// <summary>A copy of this setting, its own to change: every option as it is, an owned setting (a composite —
    /// debug's <c>length</c>, math's <c>equal</c>) copied too, so nothing is shared with this one. What the settings
    /// hand out is read-only: a caller that changes a setting changes its copy.</summary>
    internal @this Copy()
    {
        var copy = (@this)MemberwiseClone();
        // what the copy is named with is its own from here on
        copy._named = _named is null ? null : new(_named, System.StringComparer.OrdinalIgnoreCase);
        foreach (var option in Options)
            if (option.GetValue(this) is @this owned) option.SetValue(copy, owned.Copy());
        return copy;
    }

    /// <summary>This class's options — its class's (<see cref="global::app.type.list.@this.Class.Options"/>): the public
    /// settable properties it declares (the base's own members are not options).</summary>
    internal IEnumerable<System.Reflection.PropertyInfo> Options => Type.Facts(GetType()).Options;

    /// <summary>This class of options as the builder is taught it, what its type's description says: each option by the
    /// name a step writes, what it can be (a closed set's values, else its type's word) and its default, then what the
    /// setting is — a module's from its module's teaching (<c>signing.setting</c>: <c>signing/setting.description.md</c>),
    /// its options alone when there is none.</summary>
    internal global::app.type.item.prose.@this Teaching(global::app.actor.context.@this context)
    {
        var pieces = new List<object>();
        foreach (var row in Rows(context))
        {
            if (pieces.Count > 0) pieces.Add(", ");
            pieces.Add($"{row.Name}: {(row.Type.Values is { } values ? string.Join(" | ", values) : row.Type.Face)}");
            if (row.Default is global::app.type.item.@this value) pieces.AddRange([" = ", value]);
        }
        pieces.Add(".");
        var text = context.App.type.list[typeof(global::app.type.item.text.@this)];
        var options = new global::app.type.item.prose.@this(text, [.. pieces]);
        const string module = "app.module.";
        if (!Path.StartsWith(module, System.StringComparison.OrdinalIgnoreCase)) return options;
        var rest = Path[module.Length..];
        var dot = rest.IndexOf('.');
        if (dot < 0 || context.App.module.Named(rest[..dot]) is not { } owner) return options;
        var prose = new global::app.type.item.file.@this(owner.Folder.Combine($"{rest[(dot + 1)..]}.description.md"), context);
        return new global::app.type.item.prose.@this(text, [.. pieces, " ", prose]).Or(options);
    }

    /// <summary>This setting's options as the builder teaches them — each by the name a <c>%!path%</c>
    /// writes (<c>cache</c>), its type (named through <paramref name="context"/>'s types), and its default
    /// (the value itself, which writes its own text); a sensitive option shows no default. The rows the
    /// decider prompt reads from what <c>step.Setting</c> holds — the value holds what it offers. Takes the asker's context, so the value need store none.</summary>
    public global::app.type.property.list.@this Rows(global::app.actor.context.@this context)
    {
        var setting = Readable;
        var rows = new global::app.type.property.list.@this();
        foreach (var option in setting.Options)
            rows.Add(new global::app.type.property.@this
            {
                Name = char.ToLowerInvariant(option.Name[0]) + option.Name[1..],
                Type = context.App.type.list[option.PropertyType],
                Default = !option.IsDefined(typeof(global::app.SensitiveAttribute), inherit: true)
                          && option.GetValue(setting) is global::app.type.item.@this { IsNull: false } value ? value : null,
            });
        return rows;
    }
}
