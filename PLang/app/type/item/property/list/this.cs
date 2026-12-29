namespace app.type.item.property.list;

/// <summary>
/// What a program adds to a thing — its properties (<c>set %!app.home% = …</c>), each the Data it was given (its name,
/// type and properties travel with it), kept for as long as the thing lives. A thing that lives on (the app, an actor, a
/// call, a goal, a step, a module) holds one as its <c>property</c> node (<see cref="IOwner"/>); a variable's own value
/// holds one on its binding. Brackets select one by name (<c>%!app.property["home"]%</c>), a dot reads <c>list</c> and
/// then one by name; a dot on the thing itself falls through to it (<c>%!app.home%</c>). It writes each property whole
/// under its name, is made back from what it wrote, and takes part in a snapshot as the run's state.
/// </summary>
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>Plang keeps it for its things: no step names it as a type.</summary>
    public static bool Internal => true;

    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, global::app.data.@this> _property =
        new(System.StringComparer.OrdinalIgnoreCase);

    // What this list is a layer over, asked at each read: a module layer's properties read through to those of the module
    // under it as it stands, its own first. None for any other thing's.
    private readonly System.Func<@this?>? _layer;

    // The list under this one now, if any.
    private @this? Under => _layer?.Invoke();

    /// <summary>A thing's properties, none yet, born holding their type.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    /// <summary>A thing's properties, none of its own yet, over the list <paramref name="under"/> answers at each read (a
    /// module layer's: the module under's as it stands; none for any other thing's): what it adds is its own, and a name
    /// it holds none of is the one under's — what is added there later too, and the list of a layer made under it
    /// later.</summary>
    internal @this(global::app.type.@this type, System.Func<@this?>? under) : base(type) => _layer = under;

    /// <summary>A structure, navigated by name.</summary>
    public override bool IsLeaf => false;

    /// <summary>A collection: holding none, it says nothing where it is written.</summary>
    public override bool IsSequence => true;

    /// <summary>Whether a program added anything (here, or under a layer).</summary>
    public override bool IsTruthy() => !_property.IsEmpty || Under?.IsTruthy() == true;

    /// <summary>Properties are empty when no program added any (here, or under a layer).</summary>
    public override System.Threading.Tasks.ValueTask<bool> IsEmpty(global::app.actor.context.@this context) => new(!IsTruthy());

    /// <summary>The property named <paramref name="name"/>: its own, else the one under's; null when none is.</summary>
    public global::app.data.@this? this[string name] => _property.TryGetValue(name, out var property) ? property : Under?[name];

    /// <summary>Keeps <paramref name="value"/> as <paramref name="name"/>, over what was kept by that name — its own, so
    /// one under a layer is shadowed, never written.</summary>
    internal void Add(string name, global::app.data.@this value) => _property[name] = value;

    /// <summary>The properties, each the Data it was given, under its name: its own, then each of the one under's it holds
    /// none of — by name, as names are case-blind, so the same properties answer in the same order however they were
    /// added (a Data's digest covers them).</summary>
    internal System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<string, global::app.data.@this>> Members
        => _property.Concat(Under?.Members.Where(member => !_property.ContainsKey(member.Key)) ?? [])
            .OrderBy(member => member.Key, System.StringComparer.OrdinalIgnoreCase);

    /// <summary>A list holding the same properties — the list is copied, the properties shared, as a variable's copy keeps
    /// what its value was given; a layer's copy is over the same one under.</summary>
    internal @this Copy()
    {
        var copy = new @this(Type, _layer);
        foreach (var (name, property) in _property) copy._property[name] = property;
        return copy;
    }

    /// <summary>A copy holds the same properties: each the Data it was given, never a deep copy of its context.</summary>
    protected internal override global::app.type.item.@this Clone() => Copy();

    /// <summary>Brackets select one property by name; a dot reads <c>list</c>, then one by name.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key, bool isIndex)
        => isIndex ? Named(parent, key) : await Get(parent, key);

    /// <summary><c>list</c> is the properties as a list, each the Data it was given; any other name is one property.</summary>
    public override System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
        => new(string.Equals(key, "list", System.StringComparison.OrdinalIgnoreCase)
            ? new global::app.data.@this(key, new global::app.type.item.list.@this(Members.Select(member => member.Value),
                parent.Context.App.type.list[typeof(global::app.type.item.list.@this)]), parent: parent)
            : Named(parent, key));

    // One property by name, or why there is none.
    private global::app.data.@this Named(global::app.data.@this parent, string key)
        => this[key] ?? parent.Context.NotFound(key);

    /// <summary>Each property under its name, the Data it is, in name order; one held as not there (a variable a frame
    /// removed) is a bare null, which a null's own record never is.</summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        writer.BeginObject();
        foreach (var (name, property) in Members)
        {
            writer.Name(name);
            if (property is { Success: true, IsInitialized: false, IsUnsent: false }) { writer.Null(); continue; }
            try { await property.Output(writer); }
            catch (global::app.type.item.sensitive.InsideException secret) { throw secret.Under(name); }
        }
        writer.EndObject();
    }

    /// <summary>The pure core: a list passes through.</summary>
    public static @this? Create(object? raw) => raw as @this;

    /// <summary>A list passes through; what it wrote (a dict of its properties) is made back into one, each property the
    /// Data it is; anything else declines.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        if (raw is @this) return (@this)raw;
        if (raw is global::app.type.item.dict.@this dict)
        {
            var list = new @this(type ?? data.Context.App.type.list[typeof(@this)]);
            // each property by the key it was written under: a Data kept in a snapshot is named by where it is held
            // (a bare null is one held as not there)
            foreach (var name in dict.KeyNames)
                list._property[name] = dict.Stored(name) is null or global::app.type.item.@null.@this
                    ? data.Context.NotFound(name) : dict.Get(name, data.Context)!;
            return list;
        }
        data.Fail(new global::app.error.@this(
            $"%{data.Name}% holds a {(raw as global::app.type.item.@this)?.Type.Name ?? raw?.GetType().Name} — a thing's properties are made from what they wrote",
            "CreateItemDeclined", 400));
        return null;
    }

    /// <summary>Reads the list off the reader — its own <c>"property": {…}</c> object, each property the whole Data it
    /// was written as, born with the read's context.</summary>
    public static @this Read(ref global::app.type.item.kind.json.Reader json)
    {
        var list = new @this(json.Context.App.type.list[typeof(@this)]);
        if (json.Null()) return list;
        var reader = new global::app.data.reader.@this();
        json.BeginObject();
        while (json.NextName(out var name))
            list._property[name] = json.Null() ? json.Context.NotFound(name) : reader.Read(ref json);
        json.EndObject();
        return list;
    }
}
