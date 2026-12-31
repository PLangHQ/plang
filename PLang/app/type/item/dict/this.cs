using Data = global::app.data.@this;

namespace app.type.item.dict;

/// <summary>
/// The native PLang object/map value type. Holds an ordered set of named
/// <see cref="Data"/> entries (key → Data) — collections hold Data end to end,
/// so a value stored under a key keeps its own type-tag and signature instead of
/// being decomposed to a raw CLR value. Mirrors <c>app.type.item.path.@this</c>: a
/// plain domain class wrapped in <c>Data&lt;dict&gt;</c> by the parse seam and
/// the navigators, not a Data subclass.
///
/// <para>Symmetric to <c>app.type.item.list.@this</c> (the list value type):
/// <c>dict</c> owns key-lookup and serialize-as-<c>{}</c>; <c>list</c> owns
/// index navigation and serialize-as-<c>[]</c>.</para>
///
/// <para>A dict has NO per-type STJ converter — it writes itself as an object
/// <c>{}</c> through <c>Output</c> → the json.Writer's dict arm (the same path the
/// <c>application/plang</c> wire uses via Data.Normalize). Raw STJ never sees a dict
/// (that path would reflect Count/Keys/Entries and bury the real keys); reading a
/// dict is the reader's / <c>kind[json].Parse</c>'s job, never STJ reconstruction.</para>
/// </summary>
[global::app.Attributes.PlangType("dict")]
public partial class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>Catalog example — read via reflection by the schema builder.</summary>
    public static IReadOnlyList<string> Alias { get; } = ["dictionary", "map"];

    // The entries — key → raw-or-wrapped slot, mirroring list's _items. A
    // slot holds EITHER a raw CLR value (a scalar off the wire, a native
    // sub-container) OR a wrapped value (a Data / item dropped in by `set`/`add`
    // carrying its own type/signature). Store raw, type on read: an entry is made a
    // FRESH Data on read, never written back, so a read leaves the entries as they were. The entries never change: a
    // change is a new dict holding new entries.
    //
    // The entries in the order their keys were first set, each key in the casing it was first set with: a walk in
    // order is one pass over them.
    private readonly System.Collections.Immutable.ImmutableList<KeyValuePair<string, object?>> _entries;

    // Where each key's entry stands, by the dict's comparer: PLang builds its own dicts case-insensitive
    // (OrdinalIgnoreCase); a dict made over a foreign dictionary keeps whatever comparer it came with — the dict object
    // does not police casing, the construction site picks the comparer. A dict never drops a key, so a position stays.
    private readonly System.Collections.Immutable.ImmutableDictionary<string, int> _index;

    // A dict stores no context: an entry is handed out with the context of whoever asks for it
    // (Slot, Entries, Get). A stored Data keeps its own.
    /// <summary>An empty dict born holding <paramref name="type"/> — the app's dict, or the row's (its template mode),
    /// handed in by its maker; the dict itself never checks its content. O(1).</summary>
    public @this(global::app.type.@this type)
        : this(System.Collections.Immutable.ImmutableList<KeyValuePair<string, object?>>.Empty,
            System.Collections.Immutable.ImmutableDictionary.Create<string, int>(System.StringComparer.OrdinalIgnoreCase), type) { }

    /// <summary>A dict over entries already made and where each stands, so that many can share where. That the two fit is
    /// its maker's to see to: every key in <paramref name="index"/> once, at its entry's position. Beside the dict's own
    /// changes only the rows of a table are made with it. O(1).</summary>
    internal @this(System.Collections.Immutable.ImmutableList<KeyValuePair<string, object?>> entries,
        System.Collections.Immutable.ImmutableDictionary<string, int> index, global::app.type.@this type) : base(type)
    {
        _entries = entries;
        _index = index;
    }

    /// <summary>A dict's own type entity — the type owns its name (no namespace reflection). Carries
    /// the template flag so a template=plang dict resolves its %var% leaves at .Value().</summary>

    /// <summary>THE PURE CORE — a container coerces INTO nothing (highest rank), so the core only
    /// passes a <c>dict</c> through; any other value declines (<c>null</c>). Real construction
    /// (empty-string → empty, native re-tag) needs a context and lives in the courier below.</summary>
    public static @this? Create(global::app.type.item.@this value) => value as @this;

    /// <summary>The ICreate courier face — a <c>dict</c> passes through; a blank string is an empty
    /// dict (the LLM emits <c>""</c> for <c>{}</c>); a native container re-tags through its own
    /// <c>Clr</c>. Uses <c>data.Context</c> for the born-with-context construction.</summary>
    public static @this? Create(object? value, global::app.type.@this? type, global::app.data.@this data)
    {
        if (value is @this self) return self;
        var text = ((value as global::app.type.item.@this)?.Clr<object>() ?? value) as string;
        if (text != null && string.IsNullOrWhiteSpace(text)) return new @this(data.Context.App.type.list[typeof(@this)]);
        // A text holding a json object (a rendered template, an LLM's answer) is that object, read
        // through the same DOM narrower; any other text is not a dict, and is declined.
        if (text != null)
        {
            try
            {
                using var document = System.Text.Json.JsonDocument.Parse(text);
                if (document.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object)
                    return data.Context.Json.Parse(document.RootElement.Clone()) as @this;
            }
            catch (System.Text.Json.JsonException) { }
        }
        // a C# carrier holds a native mapping, which re-tags through its own Clr
        else if (value is global::app.type.clr.@this carrier) return carrier.Clr(typeof(@this), data.Context) as @this;
        if (text == null && value is not global::app.type.item.@this { IsNull: false }) return null;
        // any other value is no dict: said by its type, never by what it holds
        data.Fail(new global::app.error.@this(
            $"cannot make a 'dict' from a {(value as global::app.type.item.@this)?.Type.Name ?? "text"} value", "TypeConversionFailed", 400));
        return null;
    }

    /// <summary>A dict over a foreign CLR dictionary's entries, in its order (its slots are raw values, type-on-read).
    /// The dict takes the entries as they are when handed over; a later change to the source is not the dict's.
    /// The comparer is the source's own — PLang's own dicts are built case-insensitive
    /// via the default ctor. O(n), one pass over the source.</summary>
    internal @this(Dictionary<string, object?> backing, global::app.type.@this type) : base(type)
    {
        var entries = System.Collections.Immutable.ImmutableList.CreateBuilder<KeyValuePair<string, object?>>();
        var index = System.Collections.Immutable.ImmutableDictionary.CreateBuilder<string, int>(backing.Comparer);
        foreach (var entry in backing)
        {
            index.Add(entry.Key, entries.Count);
            entries.Add(entry);
        }
        _entries = entries.ToImmutable();
        _index = index.ToImmutable();
    }

    /// <summary>A dict no other holder's change reaches: its entries copied (a nested container copied, every other
    /// value shared), in their order, with its keys' casing. O(n), one pass; the positions are shared.</summary>
    public override global::app.type.item.@this Copy()
        => new @this(System.Collections.Immutable.ImmutableList.CreateRange(
            _entries.Select(entry => new KeyValuePair<string, object?>(entry.Key, Copied(entry.Value)))), _index, Type);

    /// <summary>A clone of each entry, each through its own Clone: a Data stays in its own context, never a copy of it
    /// (the base's structural copy would copy the context, and with it the app). O(n), one pass.</summary>
    protected internal override global::app.type.item.@this Clone()
        => new @this(System.Collections.Immutable.ImmutableList.CreateRange(
            _entries.Select(entry => new KeyValuePair<string, object?>(entry.Key, Cloned(entry.Value)))), _index, Type);

    // Type-on-read: hand back the slot `raw` under `key` as a FRESH Data born with the asker's
    // context, wrapping the raw slot into its natural type on each read — never cached back.
    // A stored Data goes by reference, with its own context. O(1).
    private Data Slot(string key, object? raw, actor.context.@this context)
    {
        // The dict key is authoritative: an entry is read under its key. A stored Data is held under its key already
        // (Put); one in a handed-in backing named otherwise (a C# dictionary's value) is answered as a copy under the
        // key — the slot, and whoever else holds that Data, unchanged.
        if (raw is Data d) return d.Name == key ? d : d.Copy(key);
        // Born a FRESH Data each read — never cached back.
        return new Data(key, global::app.type.item.@this.Create(raw, context), context: context);
    }

    /// <summary>Entry count as the PLang <c>number</c> (the public surface
    /// answers in PLang values). O(1).</summary>
    [LlmBuilder] public global::app.type.item.number.@this Count => _entries.Count;

    /// <summary>The interior raw count — loop bounds and emptiness checks. O(1).</summary>
    internal int CountRaw => _entries.Count;

    /// <summary>The dict's key (<c>%dict!key%</c>): read alone its first key, <c>.list</c> every key.</summary>
    public new key.@this Key(global::app.actor.context.@this context) => new(this, context.App.type.list[typeof(key.@this)]);

    /// <summary>A dict's own facts, read with <c>!</c>: <c>key</c>.</summary>
    internal override System.Threading.Tasks.ValueTask<Data?> Fact(string key, Data parent)
        => string.Equals(key, "key", System.StringComparison.OrdinalIgnoreCase) && parent.Context is { } context
            ? new(new Data(key, Key(context), parent: parent))
            : default;

    /// <summary>Keys in insertion order — the interior raw view. O(n) once, as the caller walks it.</summary>
    internal IEnumerable<string> KeyNames => _entries.Select(entry => entry.Key);

    /// <summary>The slot under <paramref name="key"/> as stored — a Data, or the raw value — for the
    /// context-free faces (a writer's tokens) that read the slot itself. O(log n).</summary>
    internal object? Stored(string key) => _entries[_index[key]].Value;

    /// <summary>A dict's named rows are its entries, each under its key.</summary>
    public override IEnumerable<Data> Rows(actor.context.@this context) => Entries(context);

    /// <summary>A dict also holds a quoted text that gives a name and its value (<c>"Authorization: Bearer %key%"</c>,
    /// <c>"TOKEN=%key%"</c>): one that is an entry's name, then <c>:</c> or <c>=</c>, then what that entry's value holds.
    /// The value is asked as it is written, so none of its variables is read.</summary>
    internal override async System.Threading.Tasks.ValueTask<bool> Holds(string quoted, actor.context.@this context)
    {
        if (await base.Holds(quoted, context)) return true;
        foreach (var entry in Entries(context))
        {
            if (!quoted.StartsWith(entry.Name, StringComparison.Ordinal)) continue;
            var rest = quoted[entry.Name.Length..].TrimStart();
            if (!rest.StartsWith(':') && !rest.StartsWith('=')) continue;
            var value = rest[1..].Trim();
            if (value.Length > 0 && await entry.Peek().Holds(value, context)) return true;
        }
        return false;
    }

    /// <summary>The entries in insertion order, one pass, each handed out as the caller reaches it —
    /// a raw slot as a new Data born with <paramref name="context"/>, a stored Data by reference. O(n) once.</summary>
    public IEnumerable<Data> Entries(actor.context.@this context)
    {
        foreach (var entry in _entries) yield return Slot(entry.Key, entry.Value, context);
    }

    /// <summary>Writes itself as an object whose entries each write themselves, resolved lazily as they're
    /// reached; the writer decides how an object looks (json on a json channel, json text on a text one). O(n) once.</summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        writer.BeginObject();
        // entries whose type says what is in one: where that is kept the dict says it, not each entry
        var row = Type.IsShaped ? writer.Context.App.type.list.schema.Row(Type, writer.View) : null;
        var make = row == null ? null : new global::app.type.schema.make.@this(writer.Context);
        foreach (var entry in Entries(writer.Context))
        {
            writer.Name(entry.Name);
            try { await writer.View.Entry(row == null ? entry : make!.Bare(row, entry), writer); }
            catch (global::app.type.item.sensitive.InsideException secret) { throw secret.Under(entry.Name); }
        }
        writer.EndObject();
    }

    /// <summary>Iterates as (key-name, value) pairs — the dict owns how it iterates.</summary>
    public override System.Collections.Generic.IEnumerable<(Data key, Data value)>
        EnumerateItems(global::app.actor.context.@this? context)
    {
        foreach (var entry in Entries(context!))
            yield return (new Data("", entry.Name, context: context), entry);
    }

    /// <summary>True when <paramref name="key"/> is present (distinct from a present key whose value is null).</summary>
    public bool Has(string key) => _index.ContainsKey(key);

    /// <summary>
    /// The entry Data for <paramref name="key"/>, or C# <c>null</c> when the key
    /// is absent. A present key whose value is null still returns a (null-wrapping)
    /// Data — the caller decides what missing means. Handed out with the asker's context. O(log n), one look.
    /// </summary>
    public Data? Get(string key, actor.context.@this context)
        => _index.TryGetValue(key, out var at) ? Slot(key, _entries[at].Value, context) : null;

    /// <summary>
    /// Typed path navigation over the materialized structure: dotted keys +
    /// <c>[index]</c> (e.g. <c>Get&lt;text&gt;("choices[0].message.content")</c>,
    /// <c>Get&lt;number&gt;("usage.prompt_tokens")</c>). Sync — walks the in-memory
    /// dict/list; returns the value as <typeparamref name="T"/> (converting through
    /// the type system when a segment is still raw), or null when the path misses.
    /// </summary>
    public T? Get<T>(string path, actor.context.@this context) where T : global::app.type.item.@this
    {
        object? cur = this;
        foreach (var seg in PathSegments(path))
        {
            cur = cur switch
            {
                @this d => d.Get(seg, context)?.Peek(),
                global::app.type.item.list.@this l when int.TryParse(seg, out var idx) => l.At(idx, context)?.Peek(),
                _ => null
            };
            if (cur == null) return null;
        }
        if (cur is T typed) return typed;
        // The navigated value lifts to its plang type (the source already has the shape) —
        // the type system creates it; no conversion hub.
        return global::app.type.item.@this.Create(cur, context) as T;
    }

    // Split a navigation path into segments: "choices[0].message.content" →
    // choices, 0, message, content. Dots separate keys; [n] is an index segment.
    private static System.Collections.Generic.IEnumerable<string> PathSegments(string path)
    {
        int i = 0;
        while (i < path.Length)
        {
            if (path[i] == '.') { i++; continue; }
            if (path[i] == '[')
            {
                int end = path.IndexOf(']', i);
                if (end < 0) { yield return path[(i + 1)..]; yield break; }
                yield return path[(i + 1)..end];
                i = end + 1;
            }
            else
            {
                int next = path.IndexOfAny(new[] { '.', '[' }, i);
                if (next < 0) { yield return path[i..]; yield break; }
                yield return path[i..next];
                i = next;
            }
        }
    }

    /// <summary>
    /// The dict with the entry for <paramref name="value"/>'s name added or replaced; this one is unchanged.
    /// Last-wins on a duplicate key (json object semantics), order preserved at the
    /// position of the first occurrence. O(log n).
    /// </summary>
    public @this Set(Data value) => Put(value.Name, value);

    /// <summary>
    /// The dict with <paramref name="key"/> set to a raw value — stored as-is (store raw,
    /// type on read). A scalar / native container rides verbatim; a Data carries
    /// its own type. The entry types itself when something reads it. O(log n).
    /// </summary>
    public @this Set(string key, object? value) => Put(key, value);

    /// <summary>A dict owns its child write — the dict with the key set (created or overwritten). A dict keys by
    /// name whether the leaf was <c>[k]</c> or <c>.k</c>, so <paramref name="isIndex"/> is moot. One of a schema stays one
    /// when <paramref name="value"/> is of the field's type, or the schema says nothing that could be broken.</summary>
    public override System.Threading.Tasks.ValueTask<global::app.data.@this> Set(string key, bool isIndex, object? value, actor.context.@this context)
        => Set(key, value) is var changed && Type.IsShaped ? Shaped(changed, key, value, context) : new(context.Ok(changed));

    // `changed`, this with `value` as `key`: of this one's schema when it still is one.
    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Shaped(@this changed, string key, object? value, actor.context.@this context)
    {
        try
        {
            var make = new global::app.type.schema.make.@this(context);
            var type = await make.Open(this);
            if ((type.Field(key)?.Type ?? type.Schema?.Of(key)) is not { } field)
                return context.Ok(type.Schema?.IsSilent == true ? changed.Retype(type) : changed);
            if (((value as Data)?.Peek() ?? value as global::app.type.item.@this) is not { } item) return context.Ok(changed);
            return context.Ok(await make.Is(item, field) ? changed.Retype(type) : changed);
        }
        catch (global::app.error.AppException unread) { return context.Error(unread.Error); }
    }

    /// <summary>The dict without <paramref name="key"/>. O(n): every entry after it moves.</summary>
    internal @this Remove(string key)
        => !_index.TryGetValue(key, out var at) ? this
            : new @this(_entries.RemoveAt(at), System.Collections.Immutable.ImmutableDictionary.CreateRange(_index.KeyComparer,
                _index.Where(entry => entry.Value != at).Select(entry => new KeyValuePair<string, int>(entry.Key, entry.Value > at ? entry.Value - 1 : entry.Value))),
                Type.Unshaped);

    /// <summary>
    /// A dict owns its child read — case-insensitive key lookup. A real key wins; its own surface
    /// (<c>count</c>, the members it marks) answers only when no such key exists
    /// (a literal <c>{count: "x"}</c> reads "x", not the length). One of a schema answers a field that wasn't sent
    /// before its surface; one of one type answers any name, after its surface, as empty. Absent → NotFound, so the caller
    /// falls through. An entry is handed out with the asker's context.
    /// </summary>
    public override System.Threading.Tasks.ValueTask<Data> Get(Data parent, string key)
        => Get(key, parent.Context) is { } entry ? new(entry) : Unheld(parent, key);

    // What a name this has no entry of is.
    private async System.Threading.Tasks.ValueTask<Data> Unheld(Data parent, string key)
        => (Type.Schema == null ? null : await Type.Schema.Unsent(this, key, parent.Context)) ?? await Member(parent, key)
           ?? (Type.kind as kind.element.@this)?.Unsent(key, parent.Context) ?? parent.Context.NotFound(key);

    // The one change seam: a new dict, last-wins on a duplicate key (json object
    // semantics), order and casing kept from the first occurrence. O(log n): a key held is one entry replaced, a new
    // key one entry and one position added. A change nobody checked has no schema: who checked it puts it on again.
    private @this Put(string key, object? slot)
    {
        // `@schema` is the wire marker that tags a serialized envelope — a dict
        // carrying it as a data key would be indistinguishable from an envelope
        // on read-back. Blocked at the one write seam (both Set overloads route here).
        if (string.Equals(key, "@schema", System.StringComparison.OrdinalIgnoreCase))
            throw new global::app.error.AppException(
                "'@schema' is the wire marker and cannot be a dict key.", "ReservedKey", 400);
        // A Data is held under its key: one named otherwise (a variable's binding handed in) is held as a copy under
        // the key, so the one who handed it keeps its own name.
        if (slot is Data d && d.Name != key) slot = d.Copy(key);
        return _index.TryGetValue(key, out var at)
            ? new @this(_entries.SetItem(at, new KeyValuePair<string, object?>(_entries[at].Key, slot)), _index, Type.Unshaped)
            : new @this(_entries.Add(new KeyValuePair<string, object?>(key, slot)), _index.Add(key, _entries.Count), Type.Unshaped);
    }

    /// <summary>The entry at <paramref name="key"/> a write goes into: a Data of its own (a held Data's copy), so the
    /// write makes a new value there and leaves this dict as it is; the write then sets it under the key. A key it
    /// doesn't hold is what a read answers (its own surface, else NotFound). O(log n).</summary>
    public override async System.Threading.Tasks.ValueTask<Data> Child(Data parent, string key, bool isIndex)
        => _index.TryGetValue(key, out var at)
            ? _entries[at].Value is Data held ? held.Copy(key) : Slot(key, _entries[at].Value, parent.Context)
            : await Get(parent, key, isIndex);

    /// <summary>
    /// The CLR exit door: a C# dictionary of its own, never this dict's backing. A map target (<c>object</c>,
    /// <c>IDictionary</c>, <c>Dictionary&lt;string,T&gt;</c>) gets each entry lowered as C# reads it — a raw slot as it
    /// is, a Data or an item through its own lowering — in the dict's order, keyed by the dict's own comparer (a
    /// plang dict's keys stay case-insensitive). A record target is a real conversion — each entry peeled to its raw
    /// form, then converted. A signed value never rides a typed record/map, so a value with no raw form can't be
    /// wrong-unwrapped.
    /// </summary>
    // The empty C# map a target names, keyed by this dict's comparer: object or a dictionary interface is a
    // Dictionary<string, T>; a map class is itself (with the comparer when it takes one). Null for any other target.
    private System.Collections.IDictionary? Map(System.Type target)
    {
        if (target == typeof(object)) return new Dictionary<string, object?>(_index.KeyComparer);
        if (target.IsInterface && target.IsGenericType && target.GetGenericArguments() is [var k, var v] && k == typeof(string)
            && target.IsAssignableFrom(typeof(Dictionary<,>).MakeGenericType(k, v)))
            return (System.Collections.IDictionary)System.Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(k, v), _index.KeyComparer)!;
        if (!typeof(System.Collections.IDictionary).IsAssignableFrom(target) || target.IsAbstract) return null;
        return (System.Collections.IDictionary?)(target.GetConstructor([typeof(IEqualityComparer<string>)]) is { } compared
            ? compared.Invoke([_index.KeyComparer])
            : System.Activator.CreateInstance(target));
    }

    // O(n) once for a map target, each entry lowered as it is reached.
    internal override object? Clr(System.Type target)
    {
        // A map target — each entry lowers ITSELF via Clr to the element type, recursive, no json round-trip.
        if (Map(target) is { } map)
        {
            var elementType = target.IsGenericType ? target.GetGenericArguments()[^1] : typeof(object);
            foreach (var entry in _entries)
                map[entry.Key] = entry.Value switch
                {
                    Data d => d.Clr(elementType),
                    global::app.type.item.@this iv => iv.Clr(elementType),
                    var raw => raw,
                };
            return map;
        }

        // A settable-prop CLR record target — the reflection kind builds it from THIS dict's slots
        // (each value lowers itself via its own Clr). No STJ, no self-serialize round-trip — the
        // firing site for dict.Json dies here.
        return global::app.type.item.kind.reflection.@this.Fallback.Read(this, target);
    }

    // A plang value read from this dict's slots that is born holding its type is handed the app's — the asker's
    // context names it; anything else is the record read above.
    internal override object? Clr(System.Type target, global::app.actor.context.@this? context)
        => context != null && typeof(global::app.type.item.@this).IsAssignableFrom(target)
           && target.GetConstructor([typeof(global::app.type.@this)]) is { } typed
            ? ((global::app.type.item.kind.reflection.@this)context.App.type.list["item"].kind["*"]!)
                .Read(this, typed.Invoke([context.App.type.list[target]]), context)
            : Clr(target);

    /// <summary>The entry under <paramref name="key"/> lowered to <paramref name="target"/> at the
    /// CLR exit door. A raw slot is already a CLR value, so no context is needed; a stored Data or
    /// an item lowers itself. O(log n).</summary>
    internal object? Clr(string key, System.Type target) => Stored(key) switch
    {
        Data d => d.Clr(target),
        global::app.type.item.@this item => item.Clr(target),
        var raw => ClrConvert(raw, target),
    };

    // A template=plang dict is a USE boundary when materialized (`.Value()`): each entry answers
    // through its OWN value door ONE level — a `%ref%` text leaf resolves itself (full-match →
    // the referenced value whole, even structured; partial → interpolated), a nested container
    // recurses via its own Value, a plain scalar answers itself. The referenced value's own
    // `%vars%` stay literal (the resolved value is not re-scanned). Not cached (Cacheable=false),
    // so it re-resolves against live variables every read — the resolution lives on the value, not
    // on the consumer or a sync Clr. O(n) once; the positions are shared.
    public override async System.Threading.Tasks.ValueTask<global::app.type.item.@this> Value(global::app.data.@this data)
    {
        if (Type.Template == null) return this;
        // what its entries read is plain: the app's dict, no template
        var entries = System.Collections.Immutable.ImmutableList.CreateBuilder<KeyValuePair<string, object?>>();
        foreach (var held in _entries)
        {
            var entry = Slot(held.Key, held.Value, data.Context);
            // what a variable's value came encrypted with is on the Data it names. One still to be read is read through a
            // Data of its own, so a read that fails is this dict's and never the variable's
            var named = entry.IsVariable ? await entry.Follow(data.Context) : null;
            if (named != null) entry = !named.Success || named.Peek().IsFinal ? named : named.Copy(data.Context);
            var value = await entry.Value();
            // an entry that can't be read (a %variable% not set) fails the dict, as reading it anywhere fails
            if (!entry.Success) { data.Fail(entry.Error!); return data.Empty; }
            if (named != null && !ReferenceEquals(named, entry)) named.Carry(entry);
            // a value that came encrypted keeps saying so; a closed one that arrived is here without the signature it came
            // with, and says nothing
            var row = entry.Encryption is { } encryption
                ? new Data(held.Key, value, context: data.Context) { Encryption = encryption } : null;
            row?.Changed();
            entries.Add(new KeyValuePair<string, object?>(held.Key, row?.Encryption != null ? row : value));
        }
        return new @this(entries.ToImmutable(), _index, data.Context.App.type.list[typeof(@this)]);
    }


    /// <summary>
    /// item truthiness: an empty dict is falsy, a dict with any entry is truthy —
    /// matches the falsiness of an empty list / string / null.
    /// </summary>
    public override bool IsTruthy() => _entries.Count > 0;

    /// <summary>A dict with no entries is empty.</summary>
    public override System.Threading.Tasks.ValueTask<bool> IsEmpty(actor.context.@this context) => new(_entries.Count == 0);

    /// <summary>A stamped container's render depends on outside state — never kept.</summary>
    public override bool Cacheable => Type.Template == null;

    /// <summary>A stamped container holds the variables its entries hold. O(n) once.</summary>
    public override IReadOnlyList<global::app.type.item.variable.@this> Variable
        => Type.Template == null ? [] : _entries
            .SelectMany(entry => entry.Value switch
            {
                global::app.data.@this data => data.Peek().Variable,
                global::app.type.item.@this item => item.Variable,
                _ => [],
            })
            .DistinctBy(v => v.Text).ToList();

    /// <summary>A container is never final — an entry may be non-final (a template,
    /// a nested container), so a read must go through the entry's OWN door. The dict
    /// itself is already its real shape: <c>Value()</c> returns <c>this</c> (the base),
    /// never a deep pre-render — entries render lazily where they're touched (the output
    /// loop, the compare walk, navigation). The render-recursion guard died with the
    /// pre-render: a self-referential entry (`%plan.usage% = {model:%plan.Model%}`) can
    /// no longer loop, because nothing renders the whole container at once.</summary>
    internal override bool IsFinal => false;

    /// <summary>The item membership hook — key membership (a dict "contains"
    /// a name when it has that key; values answer through navigation). The needle is read through its value door; one
    /// that holds nothing is no key.</summary>
    public override async System.Threading.Tasks.ValueTask<bool> Contains(Data needle)
        => await needle.Value() is { IsNull: false } value && Has(await value.Letters(needle.Context));

    /// <summary>A dict's field is its entry, or one that wasn't sent: its schema's, or any name of a dict of one
    /// type.</summary>
    public override System.Threading.Tasks.Task<Data?> Field(string name, actor.context.@this context)
        => Get(name, context) is { } entry ? System.Threading.Tasks.Task.FromResult<Data?>(entry) : Unsent(name, context);

    // The field `name`, which this has no entry of, when its type says one may have it; else null.
    private async System.Threading.Tasks.Task<Data?> Unsent(string name, actor.context.@this context)
        => (Type.Schema == null ? null : await Type.Schema.Unsent(this, name, context)) ?? (Type.kind as kind.element.@this)?.Unsent(name, context);

    /// <summary>A dict's fields are its keys. O(n) once, as the caller walks them.</summary>
    protected internal override IEnumerable<string> Fields => KeyNames;

    /// <summary>This dict is the subject, its own only item: kept when its field holds under the operator,
    /// else nothing is. A field it doesn't have is a misspelling, an error naming it. A field, an operator or
    /// a comparison that fails is the answer.</summary>
    public override async System.Threading.Tasks.Task<Data> Where(global::app.type.item.text.@this field,
        global::app.data.Operator op, Data value, actor.context.@this context)
    {
        if (await Field(field.ToString(), context) is not { } entry) return NoField(field.ToString(), Fields, context);
        var holds = await op.Evaluate(entry, value, context);
        if (!holds.Success) return holds;
        return holds.ToBoolean() ? context.Ok(this) : context.Ok(null, context.App.type.list["dict"]);
    }

    // ---- Comparison — the value's own behavior (see app.data.Comparison) ----

    /// <summary>Outranks every scalar — a dict never coerces into one.</summary>
    public override int Rank => 700;

    /// <summary>Equality-only: two dicts are <c>Equal</c> when they have the same keys, in any order, mapping to equal
    /// values, else <c>NotEqual</c>, never an order (the boundary errors on <c>&lt;</c>/<c>&gt;</c>); a non-dict other
    /// side → <c>Incomparable</c> (how <c>dict == number</c> errors). Each value compares itself, so a nested number
    /// widens and a nested text compares capitals or not. O(n log n) once: a pass over this dict's entries, each looked
    /// up in the other, ending at the first that differs.</summary>
    protected override async System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(global::app.type.item.@this other, global::app.actor.context.@this context)
    {
        if (other is not @this dict) return global::app.data.Comparison.Incomparable;
        if (_entries.Count != dict.CountRaw) return global::app.data.Comparison.NotEqual;
        foreach (var held in _entries)
        {
            var entry = Slot(held.Key, held.Value, context);
            if (dict.Get(held.Key, context) is not { } match
                || await entry.Compare(match) is not global::app.data.Comparison.Equal) return global::app.data.Comparison.NotEqual;
        }
        return global::app.data.Comparison.Equal;
    }

    /// <summary>Each entry's key and its value's letters, in braces, a value nobody opened read as any other; one that
    /// can't be read is the error, and a secret stops them, named by its key. O(n) once.</summary>
    internal override async System.Threading.Tasks.ValueTask<string> Letters(actor.context.@this context)
    {
        var words = new List<string>();
        foreach (var held in _entries)
        {
            var entry = Slot(held.Key, held.Value, context);
            var value = await entry.Value();
            if (entry.Error is { } failed) throw new global::app.error.AppException(failed);
            try { words.Add($"{held.Key}: {(value is null ? "" : await value.Letters(context))}"); }
            catch (global::app.type.item.sensitive.InsideException secret) { throw secret.Under(held.Key); }
        }
        return $"{{{string.Join(", ", words)}}}";
    }

    // Debug view — peeks the raw slot without materializing (a Data slot shows
    // its peeked value; a raw scalar / native container shows itself).
    public override string ToString()
        => $"{{{string.Join(", ", _entries.Select(entry => $"{entry.Key}: {(entry.Value is Data d ? d.Peek() : entry.Value)}"))}}}";
}
