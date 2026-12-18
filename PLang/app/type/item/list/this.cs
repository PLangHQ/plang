using Data = global::app.data.@this;

namespace app.type.item.list;

/// <summary>
/// The native PLang list/array value type. Holds an ordered <c>List&lt;data&gt;</c> —
/// collections hold Data end to end, so an element keeps its own type-tag and
/// signature instead of being decomposed to a raw CLR value. Peer of
/// <c>app.type.item.dict.@this</c>: <c>dict</c> owns key-lookup and serialize-as-<c>{}</c>;
/// <c>list</c> owns index/accessor navigation and serialize-as-<c>[]</c>.
///
/// <para>The <c>[JsonConverter]</c> governs the RAW-STJ projection only (plain
/// <c>application/json</c>, snapshot-clone, debug display): a list renders as a
/// <em>bare</em> value array — <c>[1,"two"]</c>, signatures absent. The
/// <c>application/plang</c> wire rides <c>Data.Normalize</c> → the json.Writer's
/// list arm, where each element self-describes as Data (so a signature survives).
/// Without the converter, raw STJ would reflect each element's <c>Data</c> C#
/// surface into junk — the same failure that gave <c>dict</c> its converter.</para>
/// </summary>
[global::app.Attributes.PlangType("list"), global::app.Attributes.Kinds]
public partial class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    // A CHUNK row: another list's elements appended in O(1) by an extend (`Add(list)`), read in
    // place as this list's elements. The meaning is recorded at ADD time — a row whose value is a
    // list but that is NOT a chunk is ONE element (a nested array, a list-valued parameter).
    private sealed record Chunk(@this List);

    /// <summary>Catalog example — read via reflection by the schema builder.</summary>
    public static IReadOnlyList<string> Alias { get; } = ["array"];

    // Store raw, type on read. A slot holds EITHER a raw CLR value (a scalar
    // literal off the wire, or a native sub-container) OR a Data (dropped in by
    // `add`/`set` carrying its own type/signature). A row is made a FRESH Data on
    // read — never written back, so the rows stay as they came (enumeration-safe).
    private readonly List<object?> _items;

    // The rows' one guard, private to the list: every mutation holds it and drops the rows' snapshot,
    // so an enumeration never sees the list mid-change, whoever else is adding. A chunk's list guards
    // its own rows.
    private readonly object _gate = new();

    // The rows as they were at the last change — copied once, the first time a reader needs them after
    // a change, and shared by every read until the next one: a read takes no lock and copies nothing.
    private object?[]? _rows;

    // The rows as they are now, for a reader to walk.
    private object?[] Now
    {
        get
        {
            if (System.Threading.Volatile.Read(ref _rows) is { } rows) return rows;
            lock (_gate) return _rows ??= _items.ToArray();
        }
    }

    // The chunk rows' lists as they were at the last change, made from the rows' snapshot and dropped with it — as the
    // one list type its subclass admits as a chunk (a TList[]).
    private System.Array? _chunks;

    // The rows by the key a subclass names for a row (goal.list: a goal by its .pr): made at the first look after an edit,
    // kept by an append, dropped by any other edit — so no edit, whichever door it came in by, leaves it behind the rows.
    // A list that names no key keeps none.
    private System.Collections.Concurrent.ConcurrentDictionary<object, object?>? _index;

    /// <summary>The key a row is found by in <see cref="Row"/>; none (null) for a list that keeps no index, the last
    /// row with a key answering for it. A key is a fact of its row while the list holds it.</summary>
    private protected virtual object? Key(object? row) => null;

    /// <summary>The row <paramref name="key"/> names, found in one look; null when no row has it.</summary>
    private protected object? Row(object key) => Keyed.GetValueOrDefault(key);

    // The rows by their keys, made at the first look after an edit.
    private System.Collections.Concurrent.ConcurrentDictionary<object, object?> Keyed
    {
        get
        {
            var index = System.Threading.Volatile.Read(ref _index);
            if (index != null) return index;
            lock (_gate)
            {
                if (_index != null) return _index;
                index = new();
                foreach (var row in Now)
                    if (Key(row) is { } key) index[key] = row;
                System.Threading.Volatile.Write(ref _index, index);
                return index;
            }
        }
    }

    /// <summary>The lists this one's chunk rows read through, in row order, as the <typeparamref name="TList"/> its
    /// subclass admits as a chunk — what a list that is a layer over another reads its misses from. None for a list no
    /// other list was appended to.</summary>
    private protected TList[] Chunks<TList>() where TList : @this
    {
        if (System.Threading.Volatile.Read(ref _chunks) is TList[] chunks) return chunks;
        lock (_gate)
        {
            if (_chunks is not TList[] lists)
                _chunks = lists = System.Array.ConvertAll(System.Array.FindAll(Now, row => row is Chunk), row => (TList)((Chunk)row!).List);
            return lists;
        }
    }

    // A list stores no context: an element is handed out with the context of whoever asks for it
    // (Items, At). A stored Data keeps its own. Every list holds the app's type its maker hands it:
    // its element kind and its template ride on that type.
    public @this(global::app.type.@this type) : this(new List<object?>(), type) { }
    public @this(IEnumerable<Data> items, global::app.type.@this type) : this(new List<object?>(items), type) { }

    /// <summary>THE PURE CORE — a container coerces INTO nothing (highest rank), so the core only
    /// passes a <c>list</c> through; any other value declines (<c>null</c>). Real construction
    /// (empty-string → empty, raw sequence → list) needs a context and lives in the courier below.</summary>
    public static @this? Create(object? value) => value as @this;

    /// <summary>The ICreate courier face — a <c>list</c> passes through; a blank string is an empty
    /// list (the LLM emits <c>""</c> for <c>[]</c>); a native sequence re-tags through its own
    /// <c>Clr</c>, as a dict does its own list form; any other value is a list of one, as the list's reader reads one
    /// value — never lowered to a list it has no form of. Uses <c>data.Context</c> for the born-with-context
    /// construction.</summary>
    public static @this? Create(object? value, global::app.type.@this? type, Data data)
    {
        if (value is @this self) return self;
        // a raw value (the string a setting's json carried) is born as its plang value first: a sequence is a list
        // itself, anything else one value
        if (value is not null and not global::app.type.item.@this)
        {
            value = global::app.type.item.@this.Create(value, data.Context);
            if (value is @this list) return list;
        }
        // the list the slot declares is the app's list type (the type that made this ask); else the app's — asked only
        // when a list is made
        global::app.type.@this Of() => type?.Is("list") == true ? type : data.Context.App.type.list["list"];
        if ((((value as global::app.type.item.@this)?.Clr<object>() ?? value) is string s) && string.IsNullOrWhiteSpace(s)) return new @this(Of());
        // Never route a list.@this through reflection (it has no parameterless ctor); the item owns its own
        // conversion.
        // a C# carrier holds a native sequence, and a dict has a list form of its own: each re-tags through its Clr
        if (value is global::app.type.clr.@this or global::app.type.item.dict.@this)
            return ((global::app.type.item.@this)value).Clr(typeof(@this), data.Context) as @this;
        return value is global::app.type.item.@this { IsNull: false } one ? new @this(new[] { one }, Of()) : null;
    }

    /// <summary>Builds from a sequence of native plang VALUES — each stored as itself, preserving
    /// the strong value (a list&lt;type&gt; keeps real type instances, never degraded to dicts on a
    /// JSON round-trip). The list owns how a sequence of values becomes its rows; callers just
    /// hand over the values.</summary>
    public @this(IEnumerable<global::app.type.item.@this> values, global::app.type.@this type)
        : this(new List<object?>(values), type) { }

    /// <summary>Aliases a foreign CLR list as this list's backing — O(1), no walk,
    /// no copy. The handoff contract: the source becomes the backing, its slots raw CLR
    /// values or plang values, each made an element when it is read. A read writes nothing
    /// back, so the source stays as it was handed over until the list itself is written.
    /// The program nodes (action.list / step.list) are born here too.</summary>
    protected internal @this(List<object?> backing, global::app.type.@this type) : base(type) => _items = backing;

    /// <summary>A list born without a type — the type list alone, the maker of types, which answers its own type
    /// from itself (one of item's two bootstraps).</summary>
    private protected @this(List<object?> backing) => _items = backing;

    /// <summary>A list no other holder's change reaches: its rows copied, in order (a nested container or a joined
    /// list copied, every other value shared), as a list of its own kind (<see cref="Holding"/>).</summary>
    public override global::app.type.item.@this Copy()
    {
        List<object?> rows;
        lock (_gate) rows = _items.Select(slot => slot is Chunk chunk ? new Chunk((@this)chunk.List.Copy()) : Copied(slot)).ToList();
        return Holding(rows);
    }

    /// <summary>A clone of each row, each through its own Clone: a Data stays in its own context, never a copy of it (the
    /// base's structural copy would copy the context, and with it the app), as a list of its own kind.</summary>
    protected internal override global::app.type.item.@this Clone()
    {
        List<object?> rows;
        lock (_gate) rows = _items.Select(slot => slot is Chunk chunk ? new Chunk((@this)chunk.List.Clone()) : Cloned(slot)).ToList();
        return Holding(rows);
    }

    /// <summary>A list of this one's kind holding <paramref name="rows"/> — a plain list keeps its element kind; a typed
    /// list (<c>list&lt;T&gt;</c>) answers its own. A list that is a program's node (its steps, its actions) is itself:
    /// a program is shared, never copied.</summary>
    private protected virtual @this Holding(List<object?> rows)
        => GetType() == typeof(@this) ? new @this(rows, Type) : this;

    /// <summary>Adopt another list's rows into a fresh instance of THIS (sub)type — the value→slot
    /// materialization when a typed node slot (<c>list&lt;action&gt;</c>) is set from a value the
    /// generic list reader produced as a base <c>list</c>. The rows are already the right elements
    /// (the element reader ran); only the container wrapper needs to be the declared type.
    /// Context-free (a program node adopts nothing run-scoped). Its maker hands it the type, carrying the
    /// source's template: a program list of `%x%` rows re-tagged into a typed slot (list&lt;LlmMessage&gt;) still
    /// renders them.</summary>
    protected @this(@this source, global::app.type.@this type) : this(new List<object?>(source.Now), type) { }

    /// <summary>The element a slot is, handed out with the asker's context: a stored Data as it is (its own context); any
    /// other slot made its element type's value at this read — a plain list's the value the raw is, a typed list's
    /// (<c>list&lt;path&gt;</c>) its element type's. Nothing is written back: the slot stays as it came, so a row read
    /// twice is made twice. A failure is the element's answer, where it is read.</summary>
    private protected virtual Data Element(object? slot, actor.context.@this context)
        => slot is Data d ? d
           : new Data("", global::app.type.item.@this.Create(slot, context), context: context);

    /// <summary>Appends a raw value (store raw, type on read) — the wire reader /
    /// literal-parse seam. A scalar rides verbatim; a native container holds its
    /// own raw slots; a Data carries its own type.</summary>
    internal @this AddRaw(object? raw)
    {
        Admit(raw);
        Append(raw);
        return this;
    }

    // The one mutation door: the edit runs under the list's lock, and the rows' snapshot is dropped with it —
    // so no write can leave a reader walking stale rows. The edit's state rides in, so the edits capture nothing.
    private void Change<TState>(TState state, System.Action<@this, TState> edit)
        => Change((state, edit), static (list, s) => { s.edit(list, s.state); return true; });

    // The same door, for an edit that answers what it did.
    private TAnswer Change<TState, TAnswer>(TState state, System.Func<@this, TState, TAnswer> edit)
    {
        lock (_gate)
        {
            var answer = edit(this, state);
            Drop();
            _index = null;
            return answer;
        }
    }

    // The door for a row added at the end: as Change, but the index kept over the rows takes the row instead of being
    // dropped, so an add costs the same however many rows the list holds.
    private void Append(object? row)
    {
        lock (_gate)
        {
            _items.Add(row);
            Drop();
            if (_index != null && Key(row) is { } key) _index[key] = row;
        }
    }

    // What is made from the rows as they were — their snapshot and the chunk lists — given up at an edit, under the
    // gate; the index each door keeps or drops itself.
    private void Drop()
    {
        _rows = null;
        _chunks = null;
    }

    // The raw slots in element order — a chunk contributes its list's slots. No Data is made: the
    // reorders (reverse, the chunk split) and the context-free faces (ToString, the CLR exit) read
    // the slots themselves.
    protected internal IEnumerable<object?> Slots()
    {
        foreach (var row in Now)
        {
            if (row is Chunk chunk)
                foreach (var s in chunk.List.Slots()) yield return s;
            else yield return row;
        }
    }

    // The slot as stored at a flattened index — a Data, or the raw value — or null when out of
    // range. The program nodes store their elements directly, so their typed / Data-row positional
    // faces read them without a context.
    private protected object? Stored(int index)
    {
        lock (_gate)
            return Locate(index, out int row, out int offset, out @this? inner)
                ? (inner != null ? inner.Stored(offset) : _items[row])
                : null;
    }

    // The stored value at a flattened index — a stored Data's value, or the raw slot itself.
    private protected object? Slot(int index) => Stored(index) is Data d ? d.Peek() : Stored(index);

    // A list is a list of ROWS (`_items`). Each row holds its raw value (or the
    // Data it was added with) and types itself on read.
    // The PUBLIC surface (Count/Items/At/enumeration/...) is the ELEMENT view: a chunk row
    // contributes its list's elements, every other row is one element (whatever its value —
    // a list-valued row is one element that is a list). The row structure is never
    // observable — an extend appends a chunk without reading the existing rows.

    /// <summary>Number of elements as the PLang <c>number</c> (a chunk contributes its list's
    /// count; any other row contributes 1). Walked on demand: a chunk aliases a list that may be
    /// mutated elsewhere, so a stored counter would stale. Of the app's number type, found through the list's own.</summary>
    [LlmBuilder] public global::app.type.item.number.@this Count => new(Type.Types?[typeof(global::app.type.item.number.@this)], CountRaw);

    /// <summary>The interior raw count — index math and loop bounds.</summary>
    internal int CountRaw
    {
        get
        {
            int n = 0;
            lock (_gate)
                foreach (var row in _items) n += LeafCount(row);
            return n;
        }
    }

    // A row's element count — a chunk contributes its list's elements; any other row is one.
    private static int LeafCount(object? row) => row is Chunk chunk ? chunk.List.CountRaw : 1;

    /// <summary>The items in order, one pass, each handed out as the caller reaches it — a raw
    /// slot as a new Data born with <paramref name="context"/>, a stored Data by reference. Nothing
    /// is built up front. A chunk yields its list's items; any other row is one item, whatever its
    /// value. A list that answers a row by another's name (an app's types, its modules) hands out that answer.</summary>
    public virtual IEnumerable<Data> Items(actor.context.@this context)
    {
        var rows = Now;
        for (int r = 0; r < rows.Length; r++)
        {
            if (rows[r] is Chunk chunk)
                foreach (var e in chunk.List.Items(context)) yield return e;
            else yield return Element(rows[r], context);
        }
    }

    /// <summary>Writes itself to the wire as a JSON array — each element self-describes
    /// (rides its own Data envelope, so a signed/typed element keeps it), resolved lazily. A kind that writes a list
    /// its own way (formal: a list of arguments) says so with its pair.</summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        // an array whose elements each self-describe (@schema).
        writer.BeginArray(CountRaw);
        foreach (var element in Items(writer.Context))
            await element.Output(writer);
        writer.EndArray();
    }

    /// <summary>In JSON Lines a list is its elements, a record each.</summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.item.kind.jsonl.Writer writer)
    {
        foreach (var element in Items(writer.Context))
            await writer.Record(element);
    }

    /// <summary>Iterates as (index, element) pairs — the list owns how it iterates.</summary>
    public override System.Collections.Generic.IEnumerable<(Data key, Data value)>
        EnumerateItems(global::app.actor.context.@this? context)
    {
        int i = 0;
        foreach (var item in Items(context!))
            yield return (new Data("", i++, context: context), item);
    }

    /// <summary>A list holds its elements by position.</summary>
    public override bool IsSequence => true;

    /// <summary>A list's named rows are its rows, each under its own name.</summary>
    public override IEnumerable<Data> Rows(actor.context.@this context) => Items(context);

    /// <summary>The flattened element Data at <paramref name="index"/>, handed out with the
    /// asker's context, or C# null when out of range. A list that answers a row by another's name hands out the row its
    /// <see cref="Items(actor.context.@this)"/> shows.</summary>
    internal virtual Data? At(int index, actor.context.@this context)
    {
        lock (_gate)
            return Locate(index, out int row, out int offset, out @this? inner)
                ? (inner != null ? inner.At(offset, context) : Element(_items[row], context))
                : null;
    }

    /// <summary>The row at <paramref name="index"/> as <see cref="Items(actor.context.@this)"/> shows it: a list whose rows
    /// are another's, resolved (each through the name it goes by), answers <see cref="At(int, actor.context.@this)"/> so.</summary>
    private protected Data? Shown(int index, actor.context.@this context)
        => index < 0 ? null : Items(context).ElementAtOrDefault(index);

    /// <summary>First flattened element, or null when empty.</summary>
    [LlmBuilder] public Data? First(actor.context.@this context) => At(0, context);

    /// <summary>Last flattened element, or null when empty.</summary>
    [LlmBuilder] public Data? Last(actor.context.@this context) => At(CountRaw - 1, context);

    /// <summary>One element picked at random, or null when empty.</summary>
    [LlmBuilder] public Data? Random(actor.context.@this context)
        => CountRaw is var count and > 0 ? At(System.Random.Shared.Next(count), context) : null;

    // Resolve an element index to the owning row + the offset within it. `inner` is the
    // chunk's list when the row is a chunk (offset indexes into it); null for a one-element
    // row (offset 0). Returns false when the index is out of range. Called under the gate — the
    // row index it answers is used before the gate is let go.
    private bool Locate(int flatIndex, out int rowIndex, out int offset, out @this? inner)
    {
        rowIndex = 0; offset = 0; inner = null;
        if (flatIndex < 0) return false;
        for (int r = 0; r < _items.Count; r++)
        {
            if (_items[r] is Chunk { List: var list })
            {
                int w = list.CountRaw;
                if (flatIndex < w) { rowIndex = r; offset = flatIndex; inner = list; return true; }
                flatIndex -= w;
            }
            else
            {
                if (flatIndex == 0) { rowIndex = r; return true; }
                flatIndex -= 1;
            }
        }
        return false;
    }

    /// <summary>Appends a single native value as ONE element — the list owns the row-wrapping,
    /// callers hand over the bare value (a <c>text</c>, a <c>timing</c>, …), never a hand-built
    /// <c>Data</c>. A list value is one element that is a list.</summary>
    public @this Add(global::app.type.item.@this value)
    {
        Admit(value);
        Append(value);
        return this;
    }

    /// <summary>Extends this list with every element of <paramref name="other"/> — O(1): appends a
    /// chunk that reads <paramref name="other"/>'s elements in place, never copying them (the
    /// <c>Add(list)</c> form — no separate AddRange). Resolves ahead of
    /// <see cref="Add(global::app.type.item.@this)"/> for a list argument.</summary>
    public @this Add(@this other)
    {
        Admit(other);
        Change(other, static (list, o) => list._items.Add(new Chunk(o)));
        return this;
    }

    /// <summary>Extends this list with every element of <paramref name="other"/> at the element
    /// <paramref name="index"/> (clamped to [0, Count]) — one chunk, never a copy.</summary>
    internal @this Insert(int index, @this other)
    {
        Admit(other);
        Change((index, other), static (list, s) =>
        {
            var (index, other) = s;
            if (index < 0) index = 0;
            if (list.Locate(index, out int row, out int offset, out @this? inner) && inner == null)
                list._items.Insert(row, new Chunk(other));
            else if (inner != null)
            {
                // inside a chunk: split it at the offset so the extend lands between its halves
                var head = new @this(inner.Slots().Take(offset).ToList(), inner.Type);
                var tail = new @this(inner.Slots().Skip(offset).ToList(), inner.Type);
                list._items[row] = new Chunk(tail);
                list._items.Insert(row, new Chunk(other));
                list._items.Insert(row, new Chunk(head));
            }
            else list._items.Add(new Chunk(other));   // index >= Count → append
        });
        return this;
    }

    internal @this Insert(global::app.type.item.number.@this index, @this other) => Insert(index.ToInt32(), other);

    public @this Add(Data item)
    {
        Admit(item);
        Append(item);
        return this;
    }

    /// <summary>Inserts <paramref name="item"/> at the flattened <paramref name="index"/>
    /// (clamped to [0, Count]).</summary>
    internal @this Insert(int index, Data item)
    {
        Admit(item);
        Change((index, item), static (list, s) =>
        {
            var (index, item) = s;
            if (index < 0) index = 0;
            if (list.Locate(index, out int row, out int offset, out @this? inner))
            {
                if (inner != null) inner.Insert(offset, item);
                else list._items.Insert(row, item);
            }
            else list._items.Add(item);   // index >= Count → append
        });
        return this;
    }

    // --- The list's own positional steps under its public faces (Add/SetAt/Remove taking values). The index
    //     args are FLATTENED — Locate maps each to its (row, offset) before editing. A `number` lowers to
    //     int HERE, inside the type, at its own index-math boundary; the int forms serve engine-interior
    //     loops. ---

    internal @this Insert(global::app.type.item.number.@this index, Data item) => Insert(index.ToInt32(), item);
    internal void RemoveAt(global::app.type.item.number.@this index) => RemoveAt(index.ToInt32());
    internal void SetAt(global::app.type.item.number.@this index, Data value) => SetAt(index.ToInt32(), value);

    /// <summary>Removes the leaf at the flattened <paramref name="index"/> (no-op when out of range).</summary>
    internal void RemoveAt(int index)
        => Change(index, static (list, index) =>
        {
            if (!list.Locate(index, out int row, out int offset, out @this? inner)) return;
            if (inner != null)
            {
                inner.RemoveAt(offset);
                if (inner.Count == 0) list._items.RemoveAt(row);   // drop an emptied chunk
            }
            else list._items.RemoveAt(row);
        });

    /// <summary>Removes the first leaf whose value equals <paramref name="value"/> through
    /// the one compare path (structural for dict/list, case-insensitive text).</summary>
    public virtual async System.Threading.Tasks.ValueTask<bool> Remove(object? value, actor.context.@this context)
    {
        // Scan the elements once to find the leaf, then a single RemoveAt — avoid the O(n²) of
        // At(i) per iteration. Membership matches only on Equal; each element compares through its
        // own door (lazy).
        var target = value as Data ?? new Data("", value, context: context);
        int i = 0;
        foreach (var element in Items(context))
        {
            if (await element.Compare(target) is global::app.data.Comparison.Equal) { RemoveAt(i); return true; }
            i++;
        }
        return false;
    }

    /// <summary>Reverses the flattened slots — collapses the rows into one flat list
    /// (a new order is a new flat list, per the row model). Answers this list.</summary>
    public @this Reverse()
    {
        var flat = Slots().ToList();
        flat.Reverse();
        ResetTo(flat);
        return this;
    }

    // The sort boundary: Comparison → sign. Nulls sort LAST (sort owns its null
    // placement — the value-model null policy answers Equal/NotEqual, which carries no
    // order); NotEqual/Incomparable between present values is a mixed list → error.
    private static async System.Threading.Tasks.ValueTask<int> OrderOf(Data a, Data b, object? va, object? vb)
    {
        // A value-less entry (the null citizen, which Peeks itself, OR an absent
        // slot, which Peeks null) sorts last; only present values are ordered.
        if (va is global::app.type.item.@this { } iva && (iva.IsNull || iva.Peek() == null)) va = null;
        if (vb is global::app.type.item.@this { } ivb && (ivb.IsNull || ivb.Peek() == null)) vb = null;
        if (va == null && vb == null) return 0;
        if (va == null) return 1;
        if (vb == null) return -1;
        return (await a.Compare(b)) switch
        {
            global::app.data.Comparison.Less => -1,
            global::app.data.Comparison.Equal => 0,
            global::app.data.Comparison.Greater => 1,
            _ => throw new global::app.data.IncomparableException(
                $"cannot order '{a.Type.Name}' against '{b.Type.Name}' — mixed or unordered values"),
        };
    }

    // Stable async merge sort — the compare is async (element doors), so List.Sort's
    // sync comparator won't do; the typed IncomparableException propagates straight up
    // (no sync-comparator exception unwrap needed).
    private static async System.Threading.Tasks.ValueTask<List<Data>> SortAsync(
        List<Data> items, System.Func<Data, Data, System.Threading.Tasks.ValueTask<int>> cmp)
    {
        if (items.Count <= 1) return items;
        int mid = items.Count / 2;
        var left = await SortAsync(items.GetRange(0, mid), cmp);
        var right = await SortAsync(items.GetRange(mid, items.Count - mid), cmp);
        var merged = new List<Data>(items.Count);
        int i = 0, j = 0;
        while (i < left.Count && j < right.Count)
            merged.Add(await cmp(left[i], right[j]) <= 0 ? left[i++] : right[j++]);
        while (i < left.Count) merged.Add(left[i++]);
        while (j < right.Count) merged.Add(right[j++]);
        return merged;
    }

    /// <summary>The one guard every new slot passes before it is stored — a row, a raw value or a
    /// Data. A list that holds only what it admits (the types) overrides it and throws on what it
    /// refuses; the base admits everything.</summary>
    protected virtual void Admit(object? slot) { }

    /// <summary>The guard for a chunk — another list read in place: each of its elements joins this
    /// one. The base admits everything, so a chunk stays O(1).</summary>
    protected virtual void Admit(@this other) { }

    // Replace the rows with a flat sequence of slots (post sort/reverse). The result is all
    // weight-1 rows — a new order is a new flat list.
    private void ResetTo(IEnumerable<object?> flat)
    {
        Change(flat.ToList(), static (list, slots) =>
        {
            list._items.Clear();
            list._items.AddRange(slots);
        });
    }


    /// <summary>Replaces (or appends at Count) the leaf at the flattened <paramref name="index"/>.</summary>
    internal void SetAt(int index, Data value) => Put(index, value);

    // The one positional write seam — a Data, or a raw value that types itself on read with the
    // context of whoever reads it.
    private void Put(int index, object? slot)
    {
        Admit(slot);
        Change((index, slot), static (list, s) =>
        {
            var (index, slot) = s;
            if (list.Locate(index, out int row, out int offset, out @this? inner))
            {
                if (inner != null) inner.Put(offset, slot);
                else list._items[row] = slot;
            }
            else if (index == list.Count) list._items.Add(slot);
        });
    }

    /// <summary>A list owns its child write — replace the element at the index. The key is already
    /// the resolved literal (data.Set resolved any <c>[%i%]</c> to its value); an out-of-range or
    /// non-numeric key is an authoring error on a list, answered as one (never silently reshaped to a dict).</summary>
    public override System.Threading.Tasks.ValueTask<global::app.data.@this> Set(string key, bool isIndex, object? value, actor.context.@this context)
    {
        if (int.TryParse(key, out var idx) && idx >= 0 && idx < CountRaw)
        {
            Put(idx, value);
            return new(context.Ok(this));
        }
        return new(context.Error(new global::app.error.@this(
            $"cannot set '[{key}]' on a list of {CountRaw} — index out of range or not numeric", "CannotSetChild", 400)));
    }

    /// <summary>
    /// Every item of the list — the list itself. A list that loads its items (goal's: the <c>.pr</c> files
    /// of the app and of <c>/system/</c>) answers them all; one with a setting class reads
    /// <paramref name="setting"/> over its setting as <paramref name="context"/>'s actor sees it, one
    /// without ignores both.
    /// </summary>
    [LlmBuilder]
    public virtual System.Threading.Tasks.ValueTask<@this> All(global::app.actor.context.@this context,
        global::app.type.item.dict.@this? setting = null)
        => System.Threading.Tasks.ValueTask.FromResult(this);

    /// <summary>
    /// A list owns its child read — a numeric key is a position; its own surface (count, first, last, random, all:
    /// the members it marks, never every public member it has) comes next, then its settings; any other key reads
    /// through to the first element (<c>%addresses.street%</c> → <c>%addresses[0].street%</c>). An element is handed
    /// out with the asker's (<paramref name="parent"/>'s) context. Out-of-range / empty → NotFound.
    /// </summary>
    public override async System.Threading.Tasks.ValueTask<Data> Get(Data parent, string key)
    {
        var context = parent.Context;
        if (int.TryParse(key, out var index))
            return At(index, context) ?? context.NotFound(key);

        // its own surface and its settings (%!app.goal.list.setting%) answer even when it holds no items
        if (await Member(parent, key) is { } member) return member;
        if (await Setting(parent, key) is { } setting) return setting;

        if (CountRaw == 0) return context.NotFound(key);
        // Implicit first: %list.street% → %list[0].street%.
        return await First(context)!.Get(key);
    }

    /// <summary>The row at a position a write goes into: kept in its slot, so the write lands in the list. Any other
    /// key is what a read answers.</summary>
    public override async System.Threading.Tasks.ValueTask<Data> Child(Data parent, string key, bool isIndex)
        => int.TryParse(key, out var index)
            ? Row(index, parent.Context) ?? parent.Context.NotFound(key)
            : await Get(parent, key, isIndex);

    // The row at a flattened index, kept: a stored Data as it is; any other slot made its element and stored in its
    // place, in one step under the list's lock, so two writes keep the same row. Null when out of range.
    private Data? Row(int index, actor.context.@this context)
        => Change((index, context), static (list, s) =>
        {
            if (!list.Locate(s.index, out int row, out int offset, out @this? inner)) return null;
            if (inner != null) return inner.Row(offset, s.context);
            if (list._items[row] is Data data) return data;
            var element = list.Element(list._items[row], s.context);
            list.Admit(element);
            list._items[row] = element;
            return element;
        });

    /// <summary>
    /// The CLR exit door: a C# list of its own, never this list's rows. A collection target
    /// (<c>List&lt;object?&gt;</c>, <c>List&lt;T&gt;</c>, an array, <c>IList</c>) gets each row lowered as C# reads it —
    /// a raw slot as it is, a Data or an item through its own lowering. A non-collection target (a string, a record
    /// built off the wire) is a real conversion — each element peeled to its raw form, then converted (a named row
    /// keeps identity). A signed value never rides a typed numeric/record list, so the wrong-unwrap of a value with no
    /// raw form (a signature) can't happen on this path.
    /// </summary>
    // A typed plang list (list<T>) asked of a plain list is this list re-tagged by list<T>'s own Create: its rows
    // move in as they are, each read as T when taken out, the list holding the app's {list, T} type.
    internal override object? Clr(System.Type target, actor.context.@this? context)
        => context != null && target.IsGenericType && target.GetGenericTypeDefinition() == typeof(@this<>) && !target.IsInstanceOfType(this)
            ? target.GetMethod(nameof(Create), [typeof(object), typeof(global::app.type.@this), typeof(Data)])!
                .Invoke(null, [this, null, new Data("", this, context: context)])
            : Clr(target);

    internal override object? Clr(System.Type target)
    {
        // A CLR collection target: each row lowers ITSELF to the element type (terminal —
        // a scalar row hits ChangeType, a nested container its own Clr), assembled into
        // the target's shape. A mutable list/array/IList fills directly; a read-only domain
        // collection (IReadOnlyList<T>: action.list, step.list — no Add) takes
        // the built sequence through its ctor.
        var element = target.IsArray ? target.GetElementType()
                 : target.IsGenericType && typeof(System.Collections.IEnumerable).IsAssignableFrom(target)
                     ? target.GetGenericArguments()[0]
                 : typeof(System.Collections.IList).IsAssignableFrom(target) ? typeof(object)
                 : ReadOnlyElement(target);
        if (element != null)
        {
            var type = typeof(List<>).MakeGenericType(element);
            var list = (System.Collections.IList)System.Activator.CreateInstance(
                target.IsArray || target.IsInterface || !typeof(System.Collections.IList).IsAssignableFrom(target)
                    ? type : target)!;
            foreach (var slot in Slots()) list.Add(Lower(slot, element));
            if (target.IsArray)
            {
                var array = System.Array.CreateInstance(element, list.Count); list.CopyTo(array, 0); return array;
            }
            if (target.IsInstanceOfType(list)) return list;   // List<T>/IList<T>/IReadOnlyList<T> target — the list IS it
            // read-only domain wrapper — hand the sequence to its ctor
            var constructor = target.GetConstructor(new[] { typeof(IReadOnlyList<>).MakeGenericType(element) })
                       ?? target.GetConstructor(new[] { typeof(IEnumerable<>).MakeGenericType(element) })
                       ?? target.GetConstructor(new[] { type });
            if (constructor != null) return constructor.Invoke(new object[] { list });
            return list;
        }

        // Non-collection target (a string, a record built off the wire, …) — fall back to
        // the shared converter over the raw form.
        var raw = new List<object?>(CountRaw);
        foreach (var slot in Slots())
            raw.Add(slot is Data { Name.Length: > 0 } named ? named : Unwrap(slot is Data data ? data.Peek() : slot));
        return ClrConvert(raw, target);
    }

    // A slot lowered to the CLR element type at the exit door. A raw CLR slot is already the
    // CLR form, so it converts without a context; a stored Data or an item lowers itself.
    private protected virtual object? Lower(object? slot, System.Type type) => slot switch
    {
        Data data => data.Clr(type),
        global::app.type.item.@this item => item.Clr(type),
        _ => ClrConvert(slot, type),
    };

    // Element type of a read-only domain collection (IReadOnlyList<T>/ICollection<T> — action.list,
    // step.list) that isn't itself a plang item (those own their own conversion). Null
    // when the target isn't such a collection.
    private static System.Type? ReadOnlyElement(System.Type target)
    {
        if (typeof(global::app.type.item.@this).IsAssignableFrom(target)) return null;
        System.Type? readOnly = null, collection = null;
        foreach (var @interface in target.GetInterfaces())
        {
            if (!@interface.IsGenericType) continue;
            var definition = @interface.GetGenericTypeDefinition();
            if (definition == typeof(IReadOnlyList<>)) readOnly = @interface.GetGenericArguments()[0];
            else if (definition == typeof(System.Collections.Generic.ICollection<>)) collection = @interface.GetGenericArguments()[0];
        }
        return readOnly ?? collection;
    }

    // A template=plang list is a USE boundary when materialized (`.Value()`): each element answers
    // through its OWN value door ONE level (a `%ref%` text leaf resolves itself, a nested container
    // recurses, a scalar answers itself). See dict.@this.Value — same rule, mirrored for a list.
    public override async System.Threading.Tasks.ValueTask<global::app.type.item.@this> Value(global::app.data.@this data)
    {
        if (Type.Template == null) return this;
        var result = new @this(data.Context.App.type.list["list"]);
        foreach (var row in Items(data.Context))
        {
            var value = await row.Value();
            // an element that can't be read (a %variable% not set) fails the list, as reading it anywhere fails
            if (!row.Success) { data.Fail(row.Error!); return data.Empty; }
            result.AddRaw(value);
        }
        return result;
    }

    private static object? Unwrap(object? value) => value switch
    {
        string or byte[] => value,
        // Any item leaf — a scalar wrapper (text/number/bool/…) OR a nested dict/list —
        // decomposes through its own Clr, so the list projects to fully-raw CLR.
        global::app.type.item.@this leaf => leaf.Clr<object>(),
        _ => value,
    };

    /// <summary>
    /// item truthiness: an empty list is falsy, a non-empty list is truthy —
    /// matches the falsiness of an empty dict / string / null.
    /// </summary>
    public override bool IsTruthy() => Count > 0;

    /// <summary>A stamped container's render depends on outside state — never kept.</summary>
    public override bool Cacheable => Type.Template == null;

    /// <summary>A stamped container holds the variables its elements hold.</summary>
    public override IReadOnlyList<global::app.type.item.variable.@this> Variable
        => Type.Template == null ? [] : Slots()
            .SelectMany(slot => slot switch
            {
                global::app.data.@this data => data.Peek().Variable,
                global::app.type.item.@this item => item.Variable,
                _ => [],
            })
            .DistinctBy(v => v.Text).ToList();

    /// <summary>A container is never final — an element may be non-final (a template,
    /// a nested container), so a read must go through the element's OWN door. The list
    /// itself is already its real shape: <c>Value()</c> returns <c>this</c> (the base),
    /// never a deep pre-render — elements render lazily where they're touched (the output
    /// loop, the compare walk, navigation).</summary>
    internal override bool IsFinal => false;

    /// <summary>The item membership hook — element equality through THE
    /// comparison entry; NotEqual/Incomparable mean "not this one", so a
    /// mixed list never errors a membership ask.</summary>
    public override async System.Threading.Tasks.ValueTask<bool> Contains(Data needle)
    {
        foreach (var element in Items(needle.Context))
            if (await element.Compare(needle) == global::app.data.Comparison.Equal) return true;
        return false;
    }

    /// <summary>The position of the first element equal to <paramref name="needle"/> (through the same
    /// comparison as <see cref="Contains(Data)"/>), or -1 when none is.</summary>
    public async System.Threading.Tasks.ValueTask<global::app.type.item.number.@this> Index(Data needle)
    {
        var position = 0;
        foreach (var element in Items(needle.Context))
        {
            if (await element.Compare(needle) == global::app.data.Comparison.Equal) return position;
            position++;
        }
        return -1;
    }

    /// <summary>The element at <paramref name="index"/> — or, out of range, an error naming the range.</summary>
    public Data At(global::app.type.item.number.@this index, actor.context.@this context)
        => At(index.ToInt32(), context) ?? OutOfRange(index, context);

    // An index this list has no element at.
    private Data OutOfRange(global::app.type.item.number.@this index, actor.context.@this context)
        => context.Error(new global::app.error.ValidationError($"Index {index} out of range (0..{CountRaw - 1})", "IndexOutOfRange"));

    /// <summary>The elements' text, one after another with <paramref name="separator"/> between them.</summary>
    public async System.Threading.Tasks.Task<Data> Join(global::app.type.item.separator.@this separator, actor.context.@this context)
    {
        var parts = new List<string>();
        foreach (var element in Items(context)) parts.Add((await element.Value())?.ToString() ?? "");
        return context.Ok<global::app.type.item.text.@this>(string.Join(separator.Characters, parts));
    }

    /// <summary>Whether any element's field holds — whether <see cref="Where"/> keeps any; an error is the answer.</summary>
    public async System.Threading.Tasks.Task<Data> Any(global::app.type.item.text.@this field, global::app.data.Operator op,
        Data value, actor.context.@this context)
    {
        var list = await Where(field, op, value, context);
        if (!list.Success) return list;
        return context.Ok<global::app.type.item.@bool.@this>(await list.Value() is @this { CountRaw: > 0 });
    }

    /// <summary>Adds <paramref name="value"/> at <paramref name="at"/> when that is a position in this list,
    /// else at the end — the value enrolls itself (a list's elements join this one, nothing copied; anything
    /// else is one element). Answers this list.</summary>
    public async System.Threading.Tasks.Task<Data> Add(Data value, global::app.type.item.number.@this at, actor.context.@this context)
    {
        if (await value.Value() is { } item) item.Enroll(this, value, at, context);
        else Place(value.Copy(context), at);
        return context.Ok(this);
    }

    /// <summary>A list enrolls in another as one chunk that reads its elements in place — later changes to
    /// it show there.</summary>
    internal override void Enroll(@this into, Data carrier, global::app.type.item.number.@this at, actor.context.@this context)
        => into.Place(this, at);

    /// <summary>A list spreads its elements, each spreading itself — a nested list's elements are lifted in
    /// its place, however deep.</summary>
    internal override async System.Threading.Tasks.ValueTask Spread(@this into, Data carrier, actor.context.@this context)
    {
        foreach (var element in Items(context))
            if (await element.Value() is { } item) await item.Spread(into, element, context);
            else into.Add(element);
    }

    // An element, or another list as one chunk, at a position in this list — else at the end.
    internal void Place(Data element, global::app.type.item.number.@this at)
    {
        if (at >= 0 && at <= Count) Insert(at, element); else Add(element);
    }

    internal void Place(@this chunk, global::app.type.item.number.@this at)
    {
        if (at >= 0 && at <= Count) Insert(at, chunk); else Add(chunk);
    }

    /// <summary>The element at <paramref name="index"/> becomes <paramref name="value"/> (pointing at its
    /// current instance) — an index outside the list is IndexOutOfRange. Answers this list.</summary>
    public async System.Threading.Tasks.Task<Data> SetAt(global::app.type.item.number.@this index, Data value,
        actor.context.@this context)
    {
        if (index < 0 || index >= Count) return OutOfRange(index, context);
        SetAt(index, new Data(value.Name, await value.Value(), value.Type, context: context));
        return context.Ok(this);
    }

    /// <summary>Removes the element at <paramref name="at"/> when one is given (-1 is none) — outside the
    /// list is IndexOutOfRange — else the first element equal to <paramref name="value"/>. Answers this list.</summary>
    public async System.Threading.Tasks.Task<Data> Remove(Data value, global::app.type.item.number.@this at,
        actor.context.@this context)
    {
        if (at >= Count) return OutOfRange(at, context);
        if (at >= 0) RemoveAt(at);
        else await Remove((object?)value, context);
        return context.Ok(this);
    }

    /// <summary>
    /// The elements in order, through THE comparison entry — so `sort` and `if a &gt; b` agree, and nulls sort
    /// last. Each element is its own key, or its <paramref name="by"/> field (`sort %people% by "age"`); equal
    /// keys keep their order. Two-phase: every key is resolved through the door first (async — all I/O lands
    /// there), then the keys in hand are ordered. Elements that have no order between them are an error. A new
    /// list, born through its type; this one is unchanged.
    /// </summary>
    public async System.Threading.Tasks.Task<Data> Sort(global::app.type.item.text.@this? by,
        global::app.type.item.@bool.@this descending, actor.context.@this context)
    {
        var flat = new List<Data>(Items(context));
        // a field no element has is a misspelling, an error naming it — as Where answers — never the list back
        // unchanged
        if (by != null && flat.Count > 0)
        {
            var name = by.ToString();
            var items = new List<global::app.type.item.@this?>();
            var any = false;
            foreach (var d in flat)
            {
                var item = await d.Value();
                items.Add(item);
                if (item != null && await item.Field(name, context) != null) any = true;
            }
            if (!any) return NoField(name, items.SelectMany(i => i?.Fields ?? []), context);
        }
        var keys = new Dictionary<Data, (Data key, object? value)>(ReferenceEqualityComparer.Instance);
        foreach (var d in flat)
        {
            var key = by == null ? d : await d.Get(by.ToString());
            keys[d] = (key, await key.Value());
        }
        List<Data> sorted;
        try
        {
            sorted = await SortAsync(flat, async (a, b) =>
            {
                var (ka, va) = keys[a];
                var (kb, vb) = keys[b];
                int c = await OrderOf(ka, kb, va, vb);
                return descending.Value ? -c : c;
            });
        }
        catch (global::app.data.IncomparableException ex)
        {
            return context.Error(new global::app.error.ValidationError(ex.Message));
        }
        return await context.App.type.list["list"].Create(sorted, context);
    }

    /// <summary>The elements with their duplicates dropped (the first of each kept) — equal through the one
    /// compare path, so equivalent dicts collapse to one. A new list, born through its type.</summary>
    public async System.Threading.Tasks.Task<Data> Unique(actor.context.@this context)
    {
        var elements = new List<Data>();
        foreach (var element in Items(context))
        {
            var seen = false;
            foreach (var k in elements)
                if (await element.Compare(k) == global::app.data.Comparison.Equal) { seen = true; break; }
            if (!seen) elements.Add(element);
        }
        return await context.App.type.list["list"].Create(elements, context);
    }

    /// <summary>The elements with every nested list's elements lifted in its place, however deep; any other
    /// element kept as it is. A new list, born through its type.</summary>
    public async System.Threading.Tasks.Task<Data> Flatten(actor.context.@this context)
    {
        var flat = new @this(context.App.type.list["list"]);
        await Spread(flat, context.Ok(this), context);
        return await context.App.type.list["list"].Create(flat, context);
    }

    /// <summary>The elements grouped by their <paramref name="key"/> field, in first-seen order: a list of
    /// <c>{key, items}</c>, each <c>items</c> what <paramref name="each"/> answers for the group's elements (they
    /// as they are, or a query's parts after the group). A key that didn't resolve is its own answer; so is a
    /// group's failure. A new list, born through its type.</summary>
    public async System.Threading.Tasks.Task<Data> Group(global::app.type.item.text.@this key,
        System.Func<@this, System.Threading.Tasks.Task<Data>> each, actor.context.@this context)
    {
        var buckets = new Dictionary<string, @this>();
        var order = new List<string>();
        foreach (var element in Items(context))
        {
            var field = await element.Get(key.ToString());
            var name = field.IsInitialized ? (await field.Value())?.ToString() ?? "" : "";
            if (!buckets.TryGetValue(name, out var bucket))
            {
                buckets[name] = bucket = new @this(context.App.type.list["list"]);
                order.Add(name);
            }
            bucket.Add(element);
        }
        var groups = new List<Dictionary<string, object?>>();
        foreach (var name in order)
        {
            var items = await each(buckets[name]);
            if (!items.Success) return items;
            groups.Add(new Dictionary<string, object?> { ["key"] = name, ["items"] = items });
        }
        return await context.App.type.list["list"].Create(groups, context);
    }

    /// <summary>A list has no field of its own (navigating it by a name reaches its elements').</summary>
    public override System.Threading.Tasks.Task<Data?> Field(string name, actor.context.@this context)
        => System.Threading.Tasks.Task.FromResult<Data?>(null);

    /// <summary>The elements whose field holds under the operator — an element without the field is handed over
    /// as NotFound, and what that means is the operator's. A field no element has is a misspelling, an error
    /// naming it; an empty list keeps nothing. An error is the answer. A new list, born through its type.</summary>
    public override async System.Threading.Tasks.Task<Data> Where(global::app.type.item.text.@this field,
        global::app.data.Operator op, Data value, actor.context.@this context)
    {
        var name = field.ToString();
        var rows = new List<(Data element, global::app.type.item.@this? item, Data? field)>();
        foreach (var element in Items(context))
        {
            var item = await element.Value();
            rows.Add((element, item, item == null ? null : await item.Field(name, context)));
        }
        if (rows.Count > 0 && rows.All(h => h.field == null))
            return NoField(name, rows.SelectMany(h => h.item?.Fields ?? []), context);

        var list = new @this(context.App.type.list["list"]);
        foreach (var (element, _, at) in rows)
        {
            var holds = await op.Evaluate(at ?? Data.NotFound(name, context), value, context);
            if (!holds.Success) return holds;
            if (holds.ToBoolean()) list.Add(element);
        }
        return await context.App.type.list["list"].Create(list, context);
    }

    // ---- Comparison (the unified hook — see app.type.compare) ----

    /// <summary>Outranks everything — a list never coerces into a scalar or dict.</summary>
    public override int Rank => 750;

    /// <summary>Lexicographic order between two lists in caller order — element pairs
    /// route through the element's own comparison (the recursion contract); the first
    /// differing pair decides and the tail never materializes (lazy short-circuit);
    /// a prefix sorts first (<c>[1,2] &lt; [1,2,3]</c>). An element pair with no order
    /// makes the pair <c>NotEqual</c> (equality still answers; ordering errors at the
    /// boundary). A non-list other side → <c>Incomparable</c>.</summary>
    protected override async System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(global::app.type.item.@this other, global::app.actor.context.@this context)
    {
        if (other is not @this list) return global::app.data.Comparison.Incomparable;
        // Walk both lists in step, one pass each — items handed out with the asker's context.
        using var left = Items(context).GetEnumerator();
        using var right = list.Items(context).GetEnumerator();
        while (true)
        {
            bool hasLeft = left.MoveNext(), hasRight = right.MoveNext();
            // A prefix sorts first ([1,2] < [1,2,3]).
            if (!hasLeft || !hasRight)
                return hasLeft ? global::app.data.Comparison.Greater
                     : hasRight ? global::app.data.Comparison.Less
                     : global::app.data.Comparison.Equal;
            var comparison = await left.Current.Compare(right.Current);   // item Data compare — lazy, first mismatch exits
            if (comparison is global::app.data.Comparison.Less or global::app.data.Comparison.Greater) return comparison;
            if (comparison is global::app.data.Comparison.NotEqual or global::app.data.Comparison.Incomparable)
                return global::app.data.Comparison.NotEqual;
        }
    }

    public override string ToString() => $"[{string.Join(", ", Slots().Select(s => s is Data d ? d.Peek() : s))}]";
}
