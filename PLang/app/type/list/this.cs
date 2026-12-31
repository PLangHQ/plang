using System.Reflection;
using app.Attributes;

namespace app.type.list;

/// <summary>
/// The types — every plang type, one set, each type owning its name, aliases, C# class and facts
/// (<c>app.Type</c>). Distinct from <c>app.type.item.list</c> (the plang list VALUE). A lookup walks
/// the set: by name or alias (the type's own <see cref="app.type.@this.Match"/>), by C# class, by
/// identity. How a type comes in lives in the <c>Registry</c> partial.
///
/// A file format is a kind of the type that reads it (png of image, md of text), declared on the type's
/// class with <c>[Format]</c>; the kind answers to its MIMEs and extensions, so a format is found by any of
/// them through <see cref="Mime(string)"/> and <see cref="Extension(string, actor.context.@this)"/>.
/// </summary>
public sealed partial class @this
{
    /// <summary>The code's types — the bottom, with nothing under it: every type its facts hold, scanned as the list is
    /// made. The types hold no context and no app: a lookup that needs the app's formats takes the caller's context.</summary>
    internal @this() : base(new List<object?>())
    {
        // the scan reads every class plang ships
        code = new Code(512);
        Reader = new reader.code(code);
        Scan();
    }

    /// <summary>The schemas: the types this app's schema files are, made by the first step that asks for one. A sub app has
    /// its maker's, whichever of them asks first.</summary>
    internal global::app.type.schema.list.@this schema => _maker?.schema ?? _schema
        ?? System.Threading.Interlocked.CompareExchange(ref _schema, new(this), null) ?? _schema;
    private global::app.type.schema.list.@this? _schema;

    // The list of the app that made this one's; null for a root app's, and for the code's.
    private readonly @this? _maker;

    /// <summary>An app's types: a layer of its own over <paramref name="under"/>, the list its origin answers, which it
    /// holds whole as its first row and reads through — no entry copied, so a type it reaches is that list's own object.
    /// What it loads is its layer's alone, read from the facts of its own code, and a kind it adds to a type below is
    /// held on its own layer of that type (<see cref="Own"/>); what the list it is over loads later is this one's too.</summary>
    internal @this(@this under) : base(new List<object?>())
    {
        code = new Code();
        Reader = new reader.layer(under.Reader);
        // the list under a root app's is the code's, every app's: its schemas are no app's files
        _maker = under.Under.Length == 0 ? null : under;
        // the scan is the list under's: this list reads no class of its own until it loads one
        base.Add(under);
    }

    /// <summary>The type list's own type, <c>{list, type}</c>, asked of itself: it is the maker of types, so it is
    /// born without one and answers from its own entries (one of item's two bootstraps; the root type is the other).</summary>
    protected internal override app.type.@this Type => this[typeof(@this)];

    /// <summary>
    /// The kind of <paramref name="type"/> — the type's own kind by its kind's name. A kind the type holds
    /// none of (a stamp written before the format was its type's: <c>{binary, json}</c>) is only a name, so
    /// it is found as <see cref="Kind(string, string?)"/> finds a name under its type.
    /// </summary>
    public global::app.type.kind.@this Kind(app.type.@this type, actor.context.@this context)
        => Kind(type.Name, type.kind is { IsEmpty: false } spelled ? spelled.Name : null);

    /// <summary>
    /// The kind the type named <paramref name="type"/> has by the name <paramref name="kind"/>: one it holds, or one
    /// it coins for the name (a list's element kind, <c>{list, path}</c>); the type's own empty kind when no kind is named or the name
    /// is the type's own format. A kind the type does NOT hold is that name with no class — asked of its parent, never
    /// of the app: a kind is found under its type, no app-wide search by bare name. The type
    /// is found by its name, and no type is made — a value writing itself asks this on every write.
    /// </summary>
    public global::app.type.kind.@this Kind(string type, string? kind)
    {
        var root = Named(type)?.kind;
        var had = string.IsNullOrEmpty(kind) ? root : root?[kind] ?? Coin(root, kind);
        return had is { Owner: not null } ? had
            : string.IsNullOrEmpty(kind) ? new app.type.@this(type).kind : new global::app.type.kind.@this(kind!);
    }

    // The kind a type of others has for the one named `name`, `kind` being its own; null when it is of nothing. A name no
    // type answers to is handed on as it is: what may be of it is the kind's to say.
    private global::app.type.kind.@this? Coin(global::app.type.kind.@this? kind, string name)
        => kind?.Coin(Named(name) ?? new app.type.@this(name));

    // The kind a type holds that answers to the key — by name, alias, MIME or extension; a type's own
    // format answers as its empty kind. Null when no type holds one. Registration keeps a MIME or an
    // extension to one kind; a name two types hold is refused here.
    private global::app.type.kind.@this? Find(string key)
    {
        global::app.type.kind.@this? match = null;
        foreach (var type in Types)
        {
            if (type.kind[key] is not { } kind) continue;
            if (match != null)
                throw new System.InvalidOperationException(
                    $"'{key}' is a kind of more than one type ({match.Owner?.Name}, {kind.Owner?.Name}) — ask the type for its kind.");
            match = kind;
        }
        return match;
    }

    /// <summary>
    /// The kind a host object of <paramref name="clr"/> is — one of item's kinds by the C# form it
    /// claims (exact wins, then the most derived assignable: <c>JsonElement</c>→json,
    /// <c>IDictionary</c>→dict, <c>IList</c>→list), else item's <c>*</c> reflection kind. Never null.
    /// </summary>
    public global::app.type.kind.@this Kind(System.Type clr)
    {
        var item = this["item"].kind;
        return item[clr] ?? item["*"]!;
    }

    /// <summary>
    /// Per-(type, kind) reader dispatch — the read side; a value writes itself. Discovers the token readers
    /// (<see cref="global::app.type.reader.ITypeReader"/>) each type ships under its serializer folder and
    /// exposes the runtime-registration seam. The single json
    /// <c>Converter</c> routes mid-graph typed fields through here.
    /// </summary>
    public reader.@this Reader { get; }

    /// <summary>
    /// The type <paramref name="name"/> names — its name or one of its aliases (<c>string</c> →
    /// text). The type carries its facts: Property / Values / Shape / Example / Description and its
    /// C# class. A spelled kind is not a name: <c>{text, md}</c> is asked by identity. Throws on a miss.
    /// </summary>
    public app.type.@this this[string name]
        => name is not null && Named(name) is { } type ? type
            : throw new KeyNotFoundException($"No PLang type registered under name '{name}'.");

    /// <summary>True when <paramref name="name"/> names a plang type — the presence question
    /// beside the indexer, which selects and throws on a miss. No name names none.</summary>
    public bool Contains(string name) => name is not null && Named(name) != null;

    /// <summary>True when some type holds a kind <paramref name="name"/> names (by name, alias, MIME or extension).</summary>
    public bool HasKind(string name) => !string.IsNullOrEmpty(name) && Types.Any(type => type.kind[name] != null);

    /// <summary>plang's own format (<c>application/plang</c>): the wire type's plang kind, as itself — what a slice is
    /// captured by, read through and written in.</summary>
    internal global::app.type.item.wire.kind.plang.@this Plang
        => (global::app.type.item.wire.kind.plang.@this)this[typeof(global::app.type.item.wire.@this)].kind["plang"]!;

    /// <summary>
    /// The format content of this MIME is — a kind of the type that reads it: <c>image/png</c> → image's png,
    /// <c>text/plain</c> → text's own, <c>application/json; charset=utf-8</c> → item's json, <c>video/mp4</c> →
    /// binary's mp4. One no format answers to is of the format it says it is written in, after its <c>+</c>:
    /// <c>application/problem+json</c> → item's json. Any other is opaque bytes: binary's own. The format decodes and
    /// encodes its content.
    /// </summary>
    public global::app.type.kind.@this Mime(string mime)
    {
        if (string.IsNullOrEmpty(mime)) return this["binary"].kind;
        if (Find(mime) is { } kind) return kind;
        var name = mime.Split(';')[0];
        return name.LastIndexOf('+') is var plus and > 0 && Format(name[(plus + 1)..]) is { } its ? its : this["binary"].kind;
    }

    /// <summary>
    /// The format <paramref name="named"/> names — by MIME (<c>application/plang</c>), name or alias (<c>json</c>), or
    /// extension (<c>.md</c>, <c>md</c>): a kind with a MIME or an extension. Null when no type reads such a format —
    /// never opaque bytes, as an unknown MIME is for content.
    /// </summary>
    public global::app.type.kind.@this? Format(string named)
    {
        if (string.IsNullOrWhiteSpace(named)) return null;
        var kind = Find(named.Trim()) ?? (named.StartsWith('.') ? null : Find("." + named.Trim()));
        return kind is { } k && (k.Mime.Count > 0 || k.Extension.Count > 0) ? k : null;
    }

    /// <summary>
    /// The type a file of this extension holds — the format with that extension, as a kind of the type that
    /// reads it: <c>.md</c> → {text, md}, agreeing with its MIME. An extension no format has is bytes of that
    /// kind (<c>.xyz</c> → {binary, xyz}); the null type for no extension.
    /// </summary>
    public app.type.@this Extension(string extension, actor.context.@this context) => Extension(extension);

    /// <summary>The type a file of this extension holds, as <see cref="Extension(string, actor.context.@this)"/> answers
    /// it — the list alone knows it, so one who holds no asker (a goal working out its .pr) asks it so.</summary>
    internal app.type.@this Extension(string extension)
    {
        if (string.IsNullOrEmpty(extension)) return app.type.@this.Null;
        var kind = Find(extension.StartsWith('.') ? extension : "." + extension);
        var name = kind?.Owner?.Name ?? "binary";
        var entry = Named(name);
        // an extension no format has is the name of the bytes' kind; a dot alone names none
        var word = kind == null ? extension.TrimStart('.') : kind.IsEmpty ? "" : kind.Name;
        return (entry?.Types ?? this).Made(entry, name, word.Length == 0 ? null : word);
    }

    /// <summary>The type content of <paramref name="kind"/> is born as: its owner, with the kind unless it is the
    /// owner's own format (bytes with no owner are binary's); a template when <paramref name="template"/> marks it
    /// one.</summary>
    internal app.type.@this Of(global::app.type.kind.@this kind, actor.context.@this context,
        global::app.type.item.template.kind.@this? template = null)
    {
        var name = kind.Owner?.Name ?? "binary";
        var entry = Named(name);
        return (entry?.Types ?? this).Made(entry, name, kind.IsEmpty ? null : kind.Name, template: template);
    }

    /// <summary>
    /// The full type for a value's type — its identity (name, kind, strict, template) with the
    /// type's facts. A choice's kind names its set, so a <c>{choice, operator}</c> carries that
    /// set's options. The kind is the type's own kind that answers to the spelled name — by name, alias or
    /// extension (<c>{text, markdown}</c> → md, <c>{image, jpeg}</c> → jpg, <c>{number, integer}</c> → int);
    /// a name the type holds no kind by is a kind of that name with no class. A name no type answers to is
    /// its bare identity.
    /// </summary>
    public app.type.@this this[app.type.@this type, actor.context.@this context] => Entry(type);

    // The list's entry for type, its kind named by the kind it carries.
    // One those two names don't say all of is itself.
    private app.type.@this Entry(app.type.@this type) => type.IsNested ? type : Full(type, type.kind is { IsEmpty: false } k ? k.Name : null);

    /// <summary>
    /// Index by CLR type — the type entity for a live CLR type's plang identity, or null when
    /// the CLR type names no plang type (a raw POCO). Null on miss (a CLR type MAY not be plang
    /// vocabulary), unlike the name door's throw-on-miss.
    /// </summary>
    public app.type.@this this[System.Type clrType]
    {
        get
        {
            // asked before, while no list it read changed since: the type it answered
            var version = Version;
            if (_classes.TryGetValue(clrType, out var kept) && kept.Version == version) return kept.Type;
            // The name comes from PlangName — the same step the facts name through, so the
            // entity's face and the facts can never disagree. A kinded family is born here with
            // its kind (already the canonical name); every other name is the named entity.
            var (name, kind) = PlangName(clrType);
            var type = kind == null ? this[name] : Full(new app.type.@this(name), kind);
            _classes[clrType] = (version, type);
            return type;
        }
    }

    // Each class's type as this list answered it, with the version of the lists it read then: kept in this list (a
    // sub app's in its own layer), so a class's naming — a walk of the types, its attributes, its kind — is done once,
    // not at every lookup. The types it answers are the ones the lists made (one object per class in every app over
    // them); a type or a kind that comes in anywhere below changes the version, and the class is named again (a raw C#
    // class a type that came in later owns among them).
    private readonly System.Collections.Concurrent.ConcurrentDictionary<System.Type, (int Version, app.type.@this Type)> _classes = new();

    // How often this list took a type or a kind (Admit, Put).
    private int _changes;

    // This list's changes and every list's under it: what a kept answer was read against.
    private int Version
    {
        get
        {
            var version = System.Threading.Volatile.Read(ref _changes);
            foreach (var under in Under) version += under.Version;
            return version;
        }
    }

    // The full type for an identity and its kind's name — the type carries its own kind of that name, its
    // behaviour with it; a choice's kind (its set) carries the set's options. The type's own format
    // answering to the name (`{text, txt}`) is the type itself, no kind.
    private app.type.@this Full(app.type.@this type, string? name)
    {
        // a full type is made by the list that made its entry (one object in every app over that list); a name no type
        // answers to, by this one
        var entry = Named(type.Name);
        return (entry?.Types ?? this).Made(entry, type.Name, name, type.Strict, type.Template);
    }

    /// <summary>The full type this list makes for its own entry (or for no entry) of <paramref name="name"/>, with the
    /// kind named <paramref name="kind"/>, strict and template, kept: a kinded type is one object here, whichever door
    /// asks (a reader's identity, a class, <see cref="app.type.@this.Kinded"/>). Nothing is made to ask it.</summary>
    internal app.type.@this Made(app.type.@this? entry, string name, string? kind, bool strict = false,
        global::app.type.item.template.kind.@this? template = null)
    {
        var made = kind == null ? null
            : entry?.kind[kind] is { } match ? (match.IsEmpty ? null : match)
            : Coin(entry?.kind, kind) ?? new global::app.type.kind.@this(kind);
        if (entry != null && made == null && !strict && template == null) return entry;
        // kept: answered with nothing made
        var key = (entry, name, made?.Name, strict, template?.Name);
        if (_full.TryGetValue(key, out var kept)) return kept;
        return _full.GetOrAdd(key, _ => entry == null
            ? new app.type.@this(name, made?.Name, strict, template) { kind = made }
            : new app.type.@this(entry, made, strict, template));
    }

    // The full types made, one per entry, kind, strict and template: a kinded type is one object in this app.
    private readonly System.Collections.Concurrent.ConcurrentDictionary<
        (app.type.@this? Entry, string Name, string? Kind, bool Strict, string? Template), app.type.@this> _full = new();

    // The container families whose element rides as the KIND (list<path> = {list, kind:path}).
    // The one generic recognition (PlangName names through it) — the element is the kind; dict's kind is the VALUE
    // (key defaults text; surface a keyed axis only if a real param needs one). Returns null for
    // non-containers (they resolve on the item/clr rungs).
    private (string Family, System.Type Element)? ContainerFamily(System.Type type)
    {
        if (type.IsArray)
        {
            var arr = type.GetElementType()!;
            return arr == typeof(byte) ? null : ("list", arr);   // byte[] is "bytes", not a list
        }
        if (type.IsGenericType)
        {
            var g = type.GetGenericTypeDefinition();
            var args = type.GetGenericArguments();
            if (g == typeof(app.type.item.list.@this<>)) return ("list", args[0]);
            if (g == typeof(List<>) || g == typeof(IList<>) || g == typeof(IEnumerable<>) || g == typeof(ICollection<>)
                || g == typeof(IReadOnlyCollection<>) || g == typeof(IReadOnlyList<>) || g == typeof(HashSet<>)
                || (g.FullName?.StartsWith("System.Collections.Immutable.ImmutableList`", StringComparison.Ordinal) ?? false)
                || (g.FullName?.StartsWith("System.Collections.Generic.ISet`", StringComparison.Ordinal) ?? false))
                return ("list", args[0]);
            if (g == typeof(Dictionary<,>) || g == typeof(IDictionary<,>)
                || (g.FullName?.StartsWith("System.Collections.Concurrent.ConcurrentDictionary`", StringComparison.Ordinal) ?? false)
                || (g.FullName?.StartsWith("System.Collections.ObjectModel.ReadOnlyDictionary`", StringComparison.Ordinal) ?? false)
                || (g.FullName?.StartsWith("System.Collections.Generic.SortedDictionary`", StringComparison.Ordinal) ?? false)
                || (g.FullName?.StartsWith("System.Collections.Immutable.ImmutableDictionary`", StringComparison.Ordinal) ?? false))
                return ("dict", args[^1]);
        }
        // A plang list<T> NODE (action.list : list<action>, step.list : list<step>) is a non-generic
        // subclass of list.@this<T> — walk to that base and take its element as the kind, so the
        // reader dispatches the element's own reader.
        for (var t = type.BaseType; t != null; t = t.BaseType)
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(app.type.item.list.@this<>))
                return ("list", t.GetGenericArguments()[0]);
        // Any other concrete CLR collection (a third-party IList<T>/IReadOnlyList<T>) IS a list<element>.
        var listIface = type.GetInterfaces().FirstOrDefault(i =>
            i.IsGenericType && (i.GetGenericTypeDefinition() == typeof(IList<>)
                             || i.GetGenericTypeDefinition() == typeof(IReadOnlyList<>)));
        return listIface != null ? ("list", listIface.GetGenericArguments()[0]) : null;
    }

    // The born-native lift is the produced type's. "Build whatever this raw
    // is" is item.@this.Create(raw, ctx) (item's own ICreate face); the registry keeps only SELECTION
    // (the identity indexer this[System.Type], the name door), never construction.

    // --- CLR type → PLang name ---

    // The plang name of a CLR type — {name, kind} — read off the types' own facts. The one naming
    // step: the entity door (this[System.Type]) builds its entity from it, and a type's facts name
    // their property types through it. Reads the set as it stands: the startup scan names property
    // types while the set is being filled. Nullability is the slot's fact, never part of a name; a
    // Data<T> slot names T; plain Data is the open item slot; a family names its content as the
    // kind; a C# shape a type owns is that type (int → number); a raw CLR type no plang type owns is clr.
    private (string Name, string? Kind) PlangName(System.Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(data.@this<>))
            type = type.GetGenericArguments()[0];
        if (type == typeof(data.@this)) return ("item", null);
        // A plang list<T> NODE (action.list : list<action>) is {list, kind: element} — named before
        // the item classes, which would answer a plain "list" with no element.
        if (typeof(app.type.item.list.@this).IsAssignableFrom(type) && ContainerFamily(type) is { } node)
            return (node.Family, Face(PlangName(node.Element)));
        // a choice by its set's name; an enum that declares none is a bare choice, a class that is no set its class's name
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(app.type.item.choice.@this<>)
            && type.GetGenericArguments()[0] is var options)
            return ("choice", options.IsEnum && options.GetCustomAttribute<global::app.Attributes.PlangTypeAttribute>(inherit: false) is null
                ? null
                : global::app.type.item.choice.set.@this.For(options, this)?.Name ?? options.Name);
        if (typeof(app.type.item.@this).IsAssignableFrom(type) && Classed(type) is { } entity)
            return (entity.Name, null);
        // the app's node for a concept (node<goal>, its current node) is a node
        if (typeof(app.type.node.@this).IsAssignableFrom(type)) return ("node", null);
        // a kind of a family: the family, with the kind whose values are this class (a setting class)
        if (typeof(app.type.item.@this).IsAssignableFrom(type) && FamilyName(type) is { } family)
            return (family, Types.FirstOrDefault(t => t.Names(family))?.kind[type]?.Name);
        // An item class is named by its own class above; a raw C# shape by the type that owns it.
        if (Types.FirstOrDefault(t => t.Owns(type)) is { } owner)
            return (owner.Name, null);
        if (ContainerFamily(type) is not { } fam) return ("clr", null);
        if (fam.Family == "dict")
        {
            var element = fam.Element;
            while (ContainerFamily(element) is { Family: "list" } row) element = row.Element;
            // plang has no dict of those, and nothing checks them: a dict of any
            if (global::app.type.schema.field.@this.Of(new app.type.@this(PlangName(element).Name)) == null) return ("dict", null);
        }
        return (fam.Family, Face(PlangName(fam.Element)));
    }

    /// <summary>The name a C# class prints as — the kind rides in the name for a family
    /// (<c>list&lt;path&gt;</c>).</summary>
    internal string Face(System.Type type) => Face(PlangName(type));

    // A {name, kind} as the entity's face prints it — the kind rides in the name for a family.
    private string Face((string Name, string? Kind) named)
        => named.Kind == null ? named.Name : $"{named.Name}<{named.Kind}>";

    // The members each class marks plang's ([LlmBuilder]) — what it declares and what it inherits, built on the first ask
    // and kept: the one source a value reads its members from and a type's offer is made of.
    private readonly System.Collections.Concurrent.ConcurrentDictionary<System.Type, property.list.@this> _member = new();

    /// <summary>The members <paramref name="clr"/> marks plang's, listed where they are declared. A method that asks
    /// only for its asker's context is read as a property (<c>%p.relative%</c>); any other is called with its arguments
    /// (<c>%x.replace("a", "b")%</c>).</summary>
    internal property.list.@this Member(System.Type clr)
        // listed by the list that made the class's type (one list per class in every app over it); a class no type is,
        // by this one
        => (Classed(clr)?.Types ?? this).Members(clr);

    // The members this list lists for a class, kept.
    private property.list.@this Members(System.Type clr)
    {
        return _member.GetOrAdd(clr, @class =>
    {
        var owner = Classed(@class)?.Name ?? app.type.item.@this.NameOf(@class);
        var list = new property.list.@this();
        var methods = new Queue<System.Reflection.MethodInfo>(@class.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
            .Where(m => System.Attribute.IsDefined(m, typeof(global::app.LlmBuilderAttribute)) && m.ReturnType != typeof(void))
            // one that the class hides with a member of its own isn't the class's: its own says whether it is listed
            .Where(m => (@class.GetMethod(m.Name, [.. m.GetParameters().Select(parameter => parameter.ParameterType)]) ?? m) == m)
            .OrderBy(m => m.MetadataToken));
        foreach (var prop in @class.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
        {
            if (!prop.CanRead || prop.Name == "EqualityContract") continue;
            if (!System.Attribute.IsDefined(prop, typeof(global::app.LlmBuilderAttribute))) continue;
            while (methods.TryPeek(out var m) && m.DeclaringType == prop.DeclaringType
                && m.MetadataToken < prop.GetMethod!.MetadataToken)
                list.Add(Method(methods.Dequeue()));
            list.Add(Property(prop.Name, prop.PropertyType, owner: owner, member: prop));
        }
        while (methods.TryDequeue(out var m)) list.Add(Method(m));
        // its settings, when it has them: a member like any other, of its settings' class, read through the owner
        if (code[@class].Setting is { } settings)
            list.Add(Property("setting", settings, owner: owner,
                member: typeof(global::app.type.item.@this).GetMethod(nameof(global::app.type.item.@this.Settings),
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)));
        return list;

        // A method as the catalog lists it: what it answers (an asynchronous one, what its task completes with), and —
        // unless it asks only for its asker — what it is called with. The asker's context and a cancellation are the
        // runtime's to give, never a step's argument.
        property.@this Method(System.Reflection.MethodInfo m)
        {
            var answers = m.ReturnType is { IsGenericType: true } task
                          && (task.GetGenericTypeDefinition() == typeof(System.Threading.Tasks.Task<>)
                              || task.GetGenericTypeDefinition() == typeof(System.Threading.Tasks.ValueTask<>))
                ? task.GenericTypeArguments[0] : m.ReturnType;
            // a member answering through a Data (so a failure rides it) answers what the Data holds
            if (answers is { IsGenericType: true } data && data.GetGenericTypeDefinition() == typeof(global::app.data.@this<>))
                answers = data.GenericTypeArguments[0];
            var parameters = m.GetParameters();
            if (parameters is [{ ParameterType: var only }] && only == typeof(actor.context.@this))
                return Property(m.Name, answers, owner: owner, member: m);
            return Property(m.Name, answers, parameters
                .Where(p => p.ParameterType != typeof(actor.context.@this) && p.ParameterType != typeof(System.Threading.CancellationToken))
                .Select(p => Property(p.Name!, p.ParameterType, optional: p.IsOptional))
                .ToList(), owner: owner, member: m);
        }
    });
    }

    /// <summary>A type's property <paramref name="name"/> of C# class <paramref name="clr"/> — its
    /// type born from its name and class directly, since a type's facts are read while the set fills. A member a step
    /// calls with <paramref name="arguments"/> carries them.</summary>
    internal property.@this Property(string name, System.Type clr, System.Collections.Generic.IReadOnlyList<property.@this>? arguments = null,
        bool optional = false, string? owner = null, System.Reflection.MemberInfo? member = null)
    {
        var (typeName, kind) = PlangName(clr);
        return new property.@this
        {
            Name = char.ToLower(name[0]) + name[1..],
            Type = new app.type.@this(typeName, Types.FirstOrDefault(t => t.Names(typeName))?.ClrType, kind),
            Arguments = arguments,
            Nullable = optional,
            Owner = owner,
            Member = member,
        };
    }

}
