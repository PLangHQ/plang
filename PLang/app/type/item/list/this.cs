using Data = global::app.data.@this;

namespace app.type.item.list;

/// <summary>
/// The native PLang list/array value type. Its rows are in order, each a value as C# has it or a <c>data</c> with a type
/// and a signature of its own; an element is given as a <c>data</c> when it is read. Peer of
/// <c>app.type.item.dict.@this</c>: <c>dict</c> owns key-lookup and serialize-as-<c>{}</c>;
/// <c>list</c> owns index/accessor navigation and serialize-as-<c>[]</c>.
///
/// <para>It writes itself as an array, and the writer's view decides how an element looks: its value alone, or, in
/// plang's own format, with its type and signature.</para>
/// </summary>
[global::app.Attributes.PlangType("list"), global::app.Attributes.Kinds]
public partial class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    // A CHUNK row: another list's elements appended in O(1) by an extend (`Add(list)`), read in
    // place as this list's elements. The meaning is recorded at ADD time — a row whose value is a
    // list but that is NOT a chunk is ONE element (a nested array, a list-valued parameter).
    private protected sealed record Chunk(@this List);

    /// <summary>Catalog example — read via reflection by the schema builder.</summary>
    public static IReadOnlyList<string> Alias { get; } = ["array"];

    // Store raw, type on read. A slot holds EITHER a raw CLR value (a scalar
    // literal off the wire, or a native sub-container) OR a Data (dropped in by
    // `add`/`set` carrying its own type/signature). A row is made a FRESH Data on
    // read — never written back. The rows never change: a change makes new rows, which a value holds as a new list and
    // a program's structure swaps in as its own (Change), so a reader walks the rows it took, whoever changes them.
    private Held _held;

    // What is made from one set of rows (their chunk lists, their index), kept with the rows it was made from: a
    // change makes new rows, so what was made from the old is never read for the new.
    private sealed record Made<T>(System.Collections.Immutable.ImmutableList<object?> Of, T Value);

    // The chunk rows' lists — as the one list type its subclass admits as a chunk (a TList[]).
    private Made<System.Array>? _chunks;

    // The rows by the key a subclass names for a row (goal.list: a goal by its .pr): made at the first look at a set of
    // rows, followed by every change after. A list that names no key keeps none.
    private Keys? _keys;

    /// <summary>The key a row is found by in <see cref="Row"/>; none (null) for a list that keeps no index. A key names
    /// one row: the index refuses a second under it (a list that takes a row in place of the one its key names says so
    /// in <see cref="Fit"/>). A key is a fact of its row while the list holds it.</summary>
    private protected virtual object? Key(object? row) => null;

    /// <summary>The row <paramref name="key"/> names, found in one look; null when no row has it. O(log n); the first
    /// look at a set of rows makes their index once, O(n), and every change after follows it.</summary>
    private protected object? Row(object key)
    {
        var held = System.Threading.Volatile.Read(ref _held);
        return Keyed(held).At(key) is int at ? held[at] : null;
    }

    // The index of `held`'s rows: the one kept for them, else made from them, once.
    private Keys Keyed(Held held)
    {
        if (System.Threading.Volatile.Read(ref _keys) is { } index && ReferenceEquals(index.Of, held.Items)) return index;
        var made = new Keys(this, held.Items);
        System.Threading.Volatile.Write(ref _keys, made);
        return made;
    }

    // The index `edit` touches on `held`, which it then follows: the one kept for its rows, else made when the edit takes
    // out or puts in a row with a key; null when the list keeps none and the edit touches no key. O(rows it touches); a
    // first make, O(n).
    private Keys? Touched(Held held, Edit edit)
    {
        if (System.Threading.Volatile.Read(ref _keys) is { } index && ReferenceEquals(index.Of, held.Items)) return index;
        for (var i = edit.At; i < edit.At + edit.Out; i++)
            if (Key(held[i]) != null) return Keyed(held);
        for (var i = 0; i < edit.Count; i++)
            if (Key(edit[i]) != null) return Keyed(held);
        return null;
    }

    /// <summary><paramref name="edit"/> as this list makes it, its rows' <paramref name="index"/> in hand (null when it
    /// keeps none): as asked. A list that takes a row in place of the one its key names (goal.list: a goal read again
    /// from its .pr) answers the replace. O(1).</summary>
    private protected virtual Edit Fit(Edit edit, Keys? index) => edit;

    /// <summary>The lists this one's chunk rows read through, in row order, as the <typeparamref name="TList"/> its
    /// subclass admits as a chunk — what a list that is a layer over another reads its misses from. None for a list no
    /// structure was appended to. O(1) once made; made once per set of rows, O(live chunks).</summary>
    private protected TList[] Chunks<TList>() where TList : @this
    {
        var held = System.Threading.Volatile.Read(ref _held);
        if (System.Threading.Volatile.Read(ref _chunks) is { Value: TList[] chunks } made && ReferenceEquals(made.Of, held.Items)) return chunks;
        var lists = held.Lists.Cast<TList>().ToArray();
        System.Threading.Volatile.Write(ref _chunks, new(held.Items, lists));
        return lists;
    }

    // A list stores no context: an element is handed out with the context of whoever asks for it
    // (Items, At). A stored Data keeps its own. Every list holds the app's type its maker hands it:
    // its element kind and its template ride on that type. Empty: O(1); from a sequence: O(n), one pass, born once.
    public @this(global::app.type.@this type) : this(System.Collections.Immutable.ImmutableList<object?>.Empty, type) { }
    public @this(IEnumerable<Data> items, global::app.type.@this type) : this(System.Collections.Immutable.ImmutableList.CreateRange<object?>(items), type) { }

    /// <summary>THE PURE CORE — a container coerces INTO nothing (highest rank), so the core only
    /// passes a <c>list</c> through; any other value declines (<c>null</c>). Real construction
    /// (empty-string → empty, raw sequence → list) needs a context and lives in the courier below.</summary>
    public static @this? Create(object? value) => value as @this;

    /// <summary>The ICreate courier face — a <c>list</c> passes through; a blank string is an empty
    /// list (the LLM emits <c>""</c> for <c>[]</c>); a native sequence re-tags through its own
    /// <c>Clr</c>; any other value, a dict too, is a list of one, as the list's reader reads one value — never lowered to a list it has no form of. Uses <c>data.Context</c> for the born-with-context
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
        // a C# carrier holds a native sequence, which re-tags through its Clr
        if (value is global::app.type.clr.@this carrier) return carrier.Clr(typeof(@this), data.Context) as @this;
        return value is global::app.type.item.@this { IsNull: false } one ? new @this(new[] { one }, Of()) : null;
    }

    /// <summary>Builds from a sequence of native plang VALUES — each stored as itself, preserving
    /// the strong value (a list&lt;type&gt; keeps real type instances, never degraded to dicts on a
    /// JSON round-trip). The list owns how a sequence of values becomes its rows; callers just
    /// hand over the values. O(n), one pass, born once.</summary>
    public @this(IEnumerable<global::app.type.item.@this> values, global::app.type.@this type)
        : this(System.Collections.Immutable.ImmutableList.CreateRange<object?>(values), type) { }

    /// <summary>A list over <paramref name="backing"/>'s slots, in order — raw CLR values or plang values, each made an
    /// element when it is read. The list takes the slots as they are when handed over; a later change to the source is
    /// not the list's. The program nodes (action.list / step.list) are born here too. O(n), one pass, born once.</summary>
    protected internal @this(List<object?> backing, global::app.type.@this type)
        : this(System.Collections.Immutable.ImmutableList.CreateRange(backing), type) { }

    // A list over rows already made, holding no chunk (a reader's, filled once). O(1).
    internal @this(System.Collections.Immutable.ImmutableList<object?> rows, global::app.type.@this type)
        : this(new Held(rows), type) { }

    // A list over rows already made, with what is known of them.
    private protected @this(Held held, global::app.type.@this type) : base(type) => _held = held;

    /// <summary>A list born without a type — the type list alone, the maker of types, which answers its own type
    /// from itself (one of item's two bootstraps).</summary>
    private protected @this(List<object?> backing) => _held = new Held(System.Collections.Immutable.ImmutableList.CreateRange(backing));

    /// <summary>A list no other holder's change reaches: its rows copied, in order (a nested container or a joined
    /// list copied, every other value shared), as a list of its own kind (<see cref="Holding"/>). O(n), one pass.</summary>
    public override global::app.type.item.@this Copy()
    {
        var held = System.Threading.Volatile.Read(ref _held);
        return Holding(new Held(System.Collections.Immutable.ImmutableList.CreateRange(
            held.Items.Select(slot => slot is Chunk chunk ? new Chunk((@this)chunk.List.Copy()) : Again(slot, Copied))), held));
    }

    /// <summary>The slot made again by <paramref name="each"/> (a copy, a clone), which is asked for each value it holds:
    /// the slot itself, unless a kind of list keeps several values in one.</summary>
    private protected virtual object? Again(object? slot, System.Func<object?, object?> each) => each(slot);

    /// <summary>A clone of each row, each through its own Clone: a Data stays in its own context, never a copy of it (the
    /// base's structural copy would copy the context, and with it the app), as a list of its own kind. O(n), one pass.</summary>
    protected internal override global::app.type.item.@this Clone()
    {
        var held = System.Threading.Volatile.Read(ref _held);
        return Holding(new Held(System.Collections.Immutable.ImmutableList.CreateRange(
            held.Items.Select(slot => slot is Chunk chunk ? new Chunk((@this)chunk.List.Clone()) : Again(slot, Cloned))), held));
    }

    /// <summary>A list of this one's kind holding <paramref name="held"/> — a plain list keeps its element kind; a typed
    /// list (<c>list&lt;T&gt;</c>) answers its own. A program's structure (<see cref="structure{T}"/>) is itself: it is
    /// shared, never copied, and a change to it is made in it (Change). O(1).</summary>
    private protected virtual @this Holding(Held held) => new @this(held, Type);

    /// <summary>A list of <paramref name="rows"/>, some of this one's elements or all in another order, as a step answers
    /// them: a plain list, whatever kind this one is; a kind whose rows are nothing without it (a table's columns)
    /// answers its own. O(1).</summary>
    internal virtual @this Of(System.Collections.Immutable.ImmutableList<object?> rows, actor.context.@this context)
        => new(rows, context.App.type.list["list"]);

    /// <summary>Each element with its row, as <see cref="Some"/> takes it back: the element itself, unless the list keeps its
    /// rows in a form only it can read. O(n) once, as the caller walks it.</summary>
    private protected virtual IEnumerable<(object? Row, Data Element)> Each(actor.context.@this context)
    {
        foreach (var element in Items(context)) yield return (element, element);
    }

    /// <summary>As <see cref="Of"/>, of rows <see cref="Each"/> gave. O(1).</summary>
    private protected virtual @this Some(System.Collections.Immutable.ImmutableList<object?> rows, actor.context.@this context) => Of(rows, context);

    // `list` as a step's answer, born through its type. O(1).
    private static System.Threading.Tasks.ValueTask<Data> Answer(@this list, actor.context.@this context) => list.Type.Create(list, context);

    /// <summary>The rows this list is when it joins another: a value never grows, so its rows, laid out there as the
    /// other's own (its rows, not its elements: nothing is read). A structure is one chunk. O(1).</summary>
    private protected virtual System.Collections.Immutable.ImmutableList<object?> Joined => Lent.Items;

    /// <summary>The rows as another list may hold them: its own, unless it keeps them in a form only it can read. O(1).</summary>
    private protected virtual Held Lent => System.Threading.Volatile.Read(ref _held);

    /// <summary>A slot as it is read by anyone but the list itself: the slot, unless the list keeps its rows in a form only
    /// it can read. O(1).</summary>
    private protected virtual object? Read(object? slot) => slot;

    /// <summary>This list as it is to be when <paramref name="slot"/> is put in it, and <paramref name="row"/>, the slot as
    /// it keeps one. A slot it doesn't admit is refused here. <paramref name="context"/> is the asker's, where there is one:
    /// a <c>data</c> has its own. O(1).</summary>
    private protected virtual @this Taking(object? slot, actor.context.@this? context, out object? row)
    {
        Admit(slot);
        row = slot;
        return this;
    }

    /// <summary>As <see cref="Taking(object?, actor.context.@this?, out object?)"/>, for all of <paramref name="other"/>'s
    /// rows.</summary>
    private protected virtual @this Taking(@this other, actor.context.@this? context, out System.Collections.Immutable.ImmutableList<object?> rows)
    {
        Admit(other);
        rows = other.Joined;
        return this;
    }

    // The one change door: the edit is worked out from the rows held (null: it changes nothing, and this list answers).
    // A value answers a new list of its own kind holding the rows it makes (Holding), this one untouched; a program's
    // structure (Holding answers itself) swaps them in as its own, in one swap, again from the rows it then holds if
    // another change landed first. A keyed list's index follows the edit, refusing a second row under a key. Costs what
    // the edit costs; a keyed list's first change makes its index, O(n), once.
    // A change nobody checked has no schema: who checked it puts it on again.
    private @this Change(System.Func<Held, Edit?> edit)
    {
        while (true)
        {
            var held = System.Threading.Volatile.Read(ref _held);
            if (edit(held) is not { } asked) return this;
            var index = Touched(held, asked);
            var change = Fit(asked, index);
            var next = held.Apply(change);
            index = index?.Follow(change, next.Items);
            var answer = Holding(next);
            if (!ReferenceEquals(answer, this)) return Type.IsShaped ? (@this)answer.Retype(Type.Unshaped) : answer;
            if (!ReferenceEquals(System.Threading.Interlocked.CompareExchange(ref _held, next, held), held)) continue;
            if (index != null) System.Threading.Volatile.Write(ref _keys, index);
            return this;
        }
    }

    /// <summary>Adopt another list's rows into a fresh instance of THIS (sub)type — the value→slot
    /// materialization when a typed node slot (<c>list&lt;action&gt;</c>) is set from a value the
    /// generic list reader produced as a base <c>list</c>. The rows are already the right elements
    /// (the element reader ran); only the container wrapper needs to be the declared type.
    /// Context-free (a program node adopts nothing run-scoped). Its maker hands it the type, carrying the
    /// source's template: a program list of `%x%` rows re-tagged into a typed slot (list&lt;LlmMessage&gt;) still
    /// renders them.</summary>
    protected @this(@this source, global::app.type.@this type) : this(source.Lent, type) { }

    /// <summary>The element a slot is, handed out with the asker's context: a stored Data as it is (its own context); any
    /// other slot made its element type's value at this read — a plain list's the value the raw is, a typed list's
    /// (<c>list&lt;path&gt;</c>) its element type's. Nothing is written back: the slot stays as it came, so a row read
    /// twice is made twice. A failure is the element's answer, where it is read.</summary>
    private protected virtual Data Element(object? slot, actor.context.@this context)
        => slot is Data d ? d
           : new Data("", global::app.type.item.@this.Create(slot, context), context: context);

    /// <summary>A raw value (store raw, type on read) at the end — the wire reader /
    /// literal-parse seam. A scalar rides verbatim; a native container holds its
    /// own raw slots; a Data carries its own type. O(log n).</summary>
    internal @this AddRaw(object? raw)
    {
        return Taking(raw, null, out var row).Change(held => new Edit(held.Items.Count, 0, row));
    }

    // The raw slots in element order — a chunk contributes its list's slots. No Data is made: the chunk split and the
    // context-free faces (ToString, the CLR exit) read the slots themselves. O(n) once, as the caller walks them.
    protected internal IEnumerable<object?> Slots() => Slots(System.Threading.Volatile.Read(ref _held));

    // The slots of these rows, in element order.
    private IEnumerable<object?> Slots(Held held)
    {
        foreach (var row in held)
        {
            if (row is Chunk chunk)
                foreach (var s in chunk.List.Slots()) yield return s;
            else yield return Read(row);
        }
    }

    // The slot as stored at a flattened index — a Data, or the raw value — or null when out of
    // range. The program nodes store their elements directly, so their typed / Data-row positional
    // faces read them without a context. O(log n), as At.
    private protected object? Stored(int index)
    {
        var held = System.Threading.Volatile.Read(ref _held);
        return held.Locate(index, out int row, out int offset, out @this? inner)
            ? (inner != null ? inner.Stored(offset) : Read(held[row]))
            : null;
    }

    // The stored value at a flattened index — a stored Data's value, or the raw slot itself. One look, as Stored.
    private protected object? Slot(int index) => Stored(index) is var stored && stored is Data d ? d.Peek() : stored;

    // A list is a list of ROWS (`_held`). Each row holds its raw value (or the
    // Data it was added with) and types itself on read.
    // The PUBLIC surface (Count/Items/At/enumeration/...) is the ELEMENT view: a chunk row
    // contributes its list's elements, every other row is one element (whatever its value —
    // a list-valued row is one element that is a list). The row structure is never
    // observable — an extend appends a chunk without reading the existing rows.

    /// <summary>Number of elements as the PLang <c>number</c> (a chunk contributes its list's
    /// count; any other row contributes 1). Known from the rows' birth; a chunk over a program's structure, which grows
    /// where it stands, is asked its own at the read. Of the app's number type, found through the list's own. O(1); with
    /// chunks over a structure, O(live chunks).</summary>
    [LlmBuilder] public global::app.type.item.number.@this Count => new(Type.Types?[typeof(global::app.type.item.number.@this)], CountRaw);

    /// <summary>The interior raw count — index math and loop bounds. O(1); with chunks over a structure, each asked its
    /// own, O(live chunks), bounded by layer depth.</summary>
    internal int CountRaw => System.Threading.Volatile.Read(ref _held).Count;

    // Whether there is no element, and the count a writer is told: known, or -1. Neither reads rows to count them.
    private bool HasNone => System.Threading.Volatile.Read(ref _held).IsEmpty;
    private protected int Known => System.Threading.Volatile.Read(ref _held).Known;

    /// <summary>The items in order, one pass, each handed out as the caller reaches it — a raw
    /// slot as a new Data born with <paramref name="context"/>, a stored Data by reference. Nothing
    /// is built up front. A chunk yields its list's items; any other row is one item, whatever its
    /// value. A list that answers a row by another's name (an app's types, its modules) hands out that answer. O(n) once,
    /// as the caller walks it.</summary>
    public virtual IEnumerable<Data> Items(actor.context.@this context)
    {
        foreach (var row in System.Threading.Volatile.Read(ref _held))
        {
            if (row is Chunk chunk)
                foreach (var e in chunk.List.Items(context)) yield return e;
            else yield return Element(Read(row), context);
        }
    }

    /// <summary>Writes itself to the wire as a JSON array — each element self-describes
    /// (rides its own Data envelope, so a signed/typed element keeps it), resolved lazily. A kind that writes a list
    /// its own way (formal: a list of arguments) says so with its pair. O(n) once.</summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        // an array whose elements each self-describe (@schema).
        writer.BeginArray(Known);
        int at = 0;
        // rows whose type says what is in one: where that is kept the list says it, not each row
        var row = Type.IsShaped ? writer.Context.App.type.list.schema.Row(Type, writer.View) : null;
        var make = row == null ? null : new global::app.type.schema.make.@this(writer.Context);
        foreach (var element in Items(writer.Context))
        {
            try { await writer.View.Entry(row == null ? element : make!.Bare(row, element), writer); }
            catch (global::app.type.item.sensitive.InsideException secret) { throw secret.Under($"[{at}]"); }
            at++;
        }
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
    /// <see cref="Items(actor.context.@this)"/> shows. O(log n); a list holding chunks over a structure asks each its count,
    /// O(live chunks), never walking its rows.</summary>
    internal virtual Data? At(int index, actor.context.@this context)
    {
        var held = System.Threading.Volatile.Read(ref _held);
        return held.Locate(index, out int row, out int offset, out @this? inner)
            ? (inner != null ? inner.At(offset, context) : Element(Read(held[row]), context))
            : null;
    }

    /// <summary>First flattened element, or null when empty. O(log n).</summary>
    [LlmBuilder] public Data? First(actor.context.@this context) => At(0, context);

    /// <summary>Last flattened element, or null when empty. O(log n): the count is known; with chunks over a structure,
    /// O(live chunks) more.</summary>
    [LlmBuilder] public Data? Last(actor.context.@this context) => At(CountRaw - 1, context);

    /// <summary>One element picked at random, or null when empty. O(log n); with chunks over a structure, as At.</summary>
    [LlmBuilder] public Data? Random(actor.context.@this context)
        => CountRaw is var count and > 0 ? At(System.Random.Shared.Next(count), context) : null;

    /// <summary>The list with a single native value added as ONE element at the end — the list owns the row-wrapping,
    /// callers hand over the bare value (a <c>text</c>, a <c>timing</c>, …), never a hand-built
    /// <c>Data</c>. A list value is one element that is a list. A value answers the new list; a program's structure is
    /// itself, changed. O(log n).</summary>
    public @this Add(global::app.type.item.@this value)
    {
        return Taking(value, null, out var row).Change(held => new Edit(held.Items.Count, 0, row));
    }

    /// <summary>The list extended with every element of <paramref name="other"/> (the <c>Add(list)</c> form — no separate
    /// AddRange). A value never grows, so its rows join as this list's own, nothing read (each still typed when read):
    /// O(its rows). A program's structure grows where it stands, so it joins as one chunk read in place: O(log n).
    /// Resolves ahead of <see cref="Add(global::app.type.item.@this)"/> for a list argument.</summary>
    public @this Add(@this other)
    {
        return Taking(other, null, out var rows).Change(held => new Edit(held.Items.Count, 0, rows: rows));
    }

    /// <summary>The list extended with every element of <paramref name="other"/> at the element
    /// <paramref name="index"/> (clamped to [0, Count]): a value's rows laid out there, O(its rows); a structure one chunk,
    /// O(log n). Inside a chunk, the chunk laid out as rows first, O(its count).</summary>
    internal @this Insert(int index, @this other)
        => Taking(other, null, out var rows).Change(held => held.Inserted(index, rows));

    /// <summary>The list with <paramref name="item"/> added at the end. O(log n).</summary>
    public @this Add(Data item)
    {
        return Taking(item, null, out var row).Change(held => new Edit(held.Items.Count, 0, row));
    }

    /// <summary>The list with <paramref name="item"/> at the flattened <paramref name="index"/>
    /// (clamped to [0, Count]). O(log n); inside a chunk, the chunk laid out as rows first, O(its count).</summary>
    internal @this Insert(int index, Data item)
    {
        return Taking(item, null, out var row).Change(held => held.Inserted(index, row));
    }

    // This list's elements, a row each, as a chunk over it is laid out when an edit reaches inside it. O(its count).
    private System.Collections.Immutable.ImmutableList<object?> Laid => System.Collections.Immutable.ImmutableList.CreateRange(Slots());

    // --- The list's own positional steps under its public faces (Add/SetAt/Remove taking values). The index
    //     args are FLATTENED — Locate maps each to its (row, offset) before editing. A `number` lowers to
    //     int HERE, inside the type, at its own index-math boundary; the int forms serve engine-interior
    //     loops. ---

    internal @this Insert(global::app.type.item.number.@this index, Data item) => Insert(index.ToInt32(), item);
    internal @this RemoveAt(global::app.type.item.number.@this index) => RemoveAt(index.ToInt32());
    internal @this SetAt(global::app.type.item.number.@this index, Data value) => SetAt(index.ToInt32(), value);

    /// <summary>The list without the leaf at the flattened <paramref name="index"/> (the same rows when out of range).
    /// O(log n); inside a chunk, the chunk laid out as rows first, O(its count).</summary>
    internal @this RemoveAt(int index)
        => Change(held => !held.Locate(index, out int row, out int offset, out @this? inner) ? null
            : inner == null ? new Edit(row, 1)
            : new Edit(row, 1, rows: inner.Laid.RemoveAt(offset)));

    /// <summary>The rows in reverse — one flat list (a new order is a new flat list, per the row model). Its rows are those
    /// it had, as it keeps them, so it stays of its type. O(n).</summary>
    public @this Reverse()
        => Typed(Change(held => new Edit(0, held.Items.Count, rows: held.Flat.Reverse())));

    // `changed`, this list with a change that keeps every row what its type says one is.
    private @this Typed(@this changed) => Type.IsShaped ? (@this)changed.Retype(Type) : changed;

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
    // (no sync-comparator exception unwrap needed). Bottom-up over one array and one buffer of the same length: runs of
    // 1, 2, 4… merged pairwise, the two swapping roles each pass. O(n log n) compares, O(n) memory once.
    private static async System.Threading.Tasks.ValueTask<T[]> Sort<T>(
        List<T> items, System.Func<T, T, System.Threading.Tasks.ValueTask<int>> cmp)
    {
        var from = items.ToArray();
        var into = new T[from.Length];
        for (int width = 1; width < from.Length; width *= 2)
        {
            for (int start = 0; start < from.Length; start += 2 * width)
            {
                int mid = System.Math.Min(start + width, from.Length), end = System.Math.Min(start + 2 * width, from.Length);
                int i = start, j = mid, k = start;
                while (i < mid && j < end) into[k++] = await cmp(from[i], from[j]) <= 0 ? from[i++] : from[j++];
                while (i < mid) into[k++] = from[i++];
                while (j < end) into[k++] = from[j++];
            }
            (from, into) = (into, from);
        }
        return from;
    }

    /// <summary>The one guard every new slot passes before it is stored — a row, a raw value or a
    /// Data. A list that holds only what it admits (the types) overrides it and throws on what it
    /// refuses; the base admits everything.</summary>
    protected virtual void Admit(object? slot) { }

    /// <summary>The guard for a chunk — another list read in place: each of its elements joins this
    /// one. The base admits everything, so a chunk stays O(1).</summary>
    protected virtual void Admit(@this other) { }

    /// <summary>The list with the leaf at the flattened <paramref name="index"/> replaced (or appended at Count).
    /// O(log n); inside a chunk, the chunk laid out as rows first, O(its count).</summary>
    internal @this SetAt(int index, Data value) => Put(index, value);

    // The one positional write seam — a Data, or a raw value that types itself on read with the
    // context of whoever reads it.
    private @this Put(int index, object? slot, actor.context.@this? context = null)
        => Taking(slot, context, out var taken).Change(held => !held.Locate(index, out int row, out int offset, out @this? inner)
            ? index == held.Count ? new Edit(held.Items.Count, 0, taken) : null
            : inner == null ? new Edit(row, 1, taken)
            : new Edit(row, 1, rows: inner.Laid.SetItem(offset, taken)));

    /// <summary>A list owns its child write — the list with the element at the index replaced. The key is already
    /// the resolved literal (data.Set resolved any <c>[%i%]</c> to its value); an out-of-range or
    /// non-numeric key is an authoring error on a list, answered as one (never silently reshaped to a dict). One of a schema
    /// stays one when <paramref name="value"/> is of the rows' type.</summary>
    public override System.Threading.Tasks.ValueTask<global::app.data.@this> Set(string key, bool isIndex, object? value, actor.context.@this context)
    {
        if (!int.TryParse(key, out var idx) || idx < 0 || idx >= CountRaw)
            return new(context.Error(new global::app.error.@this(
                $"cannot set '[{key}]' on a list of {CountRaw} — index out of range or not a whole number", "CannotSetChild", 400)));
        // a program's structure is shared, and takes nothing for a row that is there already
        if (ReferenceEquals(Holding(System.Threading.Volatile.Read(ref _held)), this)
            && ReferenceEquals(At(idx, context)?.Peek(), (value as Data)?.Peek() ?? value)) return new(context.Ok(this));
        var changed = Put(idx, value, context);
        return Type.IsShaped ? Shaped(changed, value, context) : new(context.Ok(changed));
    }

    // `changed`, this with `value` as a row: of this one's schema when it still is one.
    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Shaped(@this changed, object? value, actor.context.@this context)
    {
        try
        {
            var isRow = Type.Element is not { } element || ((value as Data)?.Peek() ?? value as global::app.type.item.@this) is { } item
                && await new global::app.type.schema.make.@this(context).Is(item, element);
            return context.Ok(isRow ? Typed(changed) : changed);
        }
        catch (global::app.error.AppException unread) { return context.Error(unread.Error); }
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

        // Implicit first: %list.street% → %list[0].street%.
        return First(context) is { } first ? await first.Get(key) : context.NotFound(key);
    }

    /// <summary>The row at a position a write goes into: a Data of its own (a stored Data's copy), so the write makes a
    /// new value there and leaves this list as it is; the write then sets it at the position. Any other key is what a
    /// read answers.</summary>
    public override async System.Threading.Tasks.ValueTask<Data> Child(Data parent, string key, bool isIndex)
    {
        if (!int.TryParse(key, out var index)) return await Get(parent, key, isIndex);
        return Stored(index) is Data stored ? stored.Copy(stored.Name) : At(index, parent.Context) ?? parent.Context.NotFound(key);
    }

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
            // an array: filled from the slots, one copy. The rows never change; a chunk over a structure, which grows
            // where it stands, is read up to the count taken.
            if (target.IsArray)
            {
                var held = System.Threading.Volatile.Read(ref _held);
                var array = System.Array.CreateInstance(element, held.Count);
                var at = 0;
                foreach (var slot in Slots(held))
                {
                    if (at == array.Length) break;
                    array.SetValue(Lower(slot, element), at++);
                }
                return array;
            }
            var type = typeof(List<>).MakeGenericType(element);
            var list = (System.Collections.IList)System.Activator.CreateInstance(
                target.IsInterface || !typeof(System.Collections.IList).IsAssignableFrom(target) ? type : target)!;
            foreach (var slot in Slots()) list.Add(Lower(slot, element));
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
    // recurses, a scalar answers itself). See dict.@this.Value — same rule, mirrored for a list. O(n) once, born once.
    public override async System.Threading.Tasks.ValueTask<global::app.type.item.@this> Value(global::app.data.@this data)
    {
        if (Type.Template == null) return this;
        var rows = System.Collections.Immutable.ImmutableList.CreateBuilder<object?>();
        foreach (var item in Items(data.Context))
        {
            // what a variable's value came encrypted with is on the Data it names, and stays with it, as in a dict. One
            // still to be read is read through a Data of its own, so a read that fails is never the variable's
            var named = item.IsVariable ? await item.Follow(data.Context) : null;
            var element = named == null ? item : !named.Success || named.Peek().IsFinal ? named : named.Copy(data.Context);
            var value = await element.Value();
            // an element that can't be read (a %variable% not set) fails the list, as reading it anywhere fails
            if (!element.Success) { data.Fail(element.Error!); return data.Empty; }
            if (named != null && !ReferenceEquals(named, element)) named.Carry(element);
            var row = element.Encryption is { } encryption
                ? new Data("", value, context: data.Context) { Encryption = encryption } : null;
            row?.Changed();
            rows.Add(row?.Encryption != null ? row : value);
        }
        return new @this(rows.ToImmutable(), data.Context.App.type.list["list"]);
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
    public override bool IsTruthy() => !HasNone;

    /// <summary>A list with no rows is empty.</summary>
    public override System.Threading.Tasks.ValueTask<bool> IsEmpty(global::app.actor.context.@this context) => new(HasNone);

    /// <summary>A stamped container's render depends on outside state — never kept.</summary>
    public override bool Cacheable => Type.Template == null;

    /// <summary>A stamped container holds the variables its elements hold. O(n) once.</summary>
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
    /// mixed list never errors a membership ask. O(n) once, up to the first equal element.</summary>
    public override async System.Threading.Tasks.ValueTask<bool> Contains(Data needle)
    {
        foreach (var element in Items(needle.Context))
            if (await element.Compare(needle) == global::app.data.Comparison.Equal) return true;
        return false;
    }

    /// <summary>The position of the first element equal to <paramref name="needle"/> (through the same
    /// comparison as <see cref="Contains(Data)"/>), or -1 when none is. O(n) once, up to the first equal element.</summary>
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

    /// <summary>The element at <paramref name="index"/> — or, out of range, an error naming the range. O(log n).</summary>
    public Data At(global::app.type.item.number.@this index, actor.context.@this context)
        => At(index.ToInt32(), context) ?? OutOfRange(index, context);

    // An index this list has no element at.
    private Data OutOfRange(global::app.type.item.number.@this index, actor.context.@this context)
        => context.Error(new global::app.error.ValidationError($"Index {index} out of range (0..{CountRaw - 1})", "IndexOutOfRange"));

    /// <summary>The elements' text, one after another with <paramref name="separator"/> between them. An element that is a
    /// secret, or holds one, gives no letters to join: the error says to write one text. One that can't be read is the
    /// answer. O(n) once.</summary>
    public async System.Threading.Tasks.Task<Data> Join(global::app.type.item.separator.@this separator, actor.context.@this context)
    {
        try { return context.Ok<global::app.type.item.text.@this>(string.Join(separator.Characters, await Words(context))); }
        catch (global::app.type.item.sensitive.InsideException inside)
        {
            return context.Error(new global::app.error.@this(
                $"can't join: {inside.Error.Message}. To put a secret after a text, write them as one: \"%salt%%password%\"",
                "ElementNotJoined", 400) { list = [inside.Error] });
        }
        catch (global::app.error.AppException refused) { return context.Error(refused.Error); }
    }

    /// <summary>Each element's letters, in order; one that holds nothing has none, one that can't be read stops them with
    /// its error, and a secret stops them, one inside an element named by its place. O(n) once.</summary>
    internal async System.Threading.Tasks.Task<List<string>> Words(actor.context.@this context)
    {
        var words = new List<string>();
        foreach (var element in Items(context))
        {
            var value = await element.Value();
            if (element.Error is { } failed) throw new global::app.error.AppException(failed);
            try { words.Add(value is null ? "" : await value.Letters(context)); }
            catch (global::app.type.item.sensitive.InsideException secret) { throw secret.Under($"[{words.Count}]"); }
        }
        return words;
    }

    /// <summary>Its elements' letters, in brackets.</summary>
    internal override async System.Threading.Tasks.ValueTask<string> Letters(actor.context.@this context)
        => $"[{string.Join(", ", await Words(context))}]";

    /// <summary>Whether any element's field holds — whether <see cref="Where"/> would keep any; an error is the answer.
    /// The elements are judged one at a time and the first that holds answers: O(n) at most, stopping there. A field no
    /// element judged has is a misspelling, an error naming it.</summary>
    public async System.Threading.Tasks.Task<Data> Any(global::app.type.item.text.@this field, global::app.data.Operator op,
        Data value, actor.context.@this context)
    {
        var name = field.ToString();
        // the field names seen, kept only while no element has the field (they name a misspelling's neighbours)
        HashSet<string>? known = new(StringComparer.OrdinalIgnoreCase);
        var judged = false;
        await foreach (var (_, item, has, holds) in Judged(name, op, value, context))
        {
            judged = true;
            if (has) known = null;
            else known?.UnionWith(item?.Fields ?? []);
            if (!holds.Success) return holds;
            if (holds.ToBoolean()) return context.Ok<global::app.type.item.@bool.@this>(true);
        }
        if (judged && known != null) return NoField(name, known, context);
        return context.Ok<global::app.type.item.@bool.@this>(false);
    }

    // Each element judged as it is reached: its row, its value, whether that has the field, and what the operator
    // answers for the field (NotFound when it hasn't; a failure is the operator's answer). Lazy: an asker that has its
    // answer stops the walk.
    private async IAsyncEnumerable<(object? Row, global::app.type.item.@this? Item, bool Has, Data Holds)> Judged(
        string name, global::app.data.Operator op, Data value, actor.context.@this context)
    {
        foreach (var (row, element) in Each(context))
        {
            var item = await element.Value();
            var at = item == null ? null : await item.Field(name, context);
            yield return (row, item, at != null, await op.Evaluate(at ?? Data.NotFound(name, context), value, context));
        }
    }

    /// <summary>The list with <paramref name="value"/> added at <paramref name="at"/> when that is a position in it,
    /// else at the end — the value enrolls itself (a list's elements join this one, nothing copied; anything
    /// else is one element). Each that isn't yet what the list says its rows are is made that, and one that doesn't fit is
    /// the error. O(log n) for each.</summary>
    public async System.Threading.Tasks.Task<Data> Add(Data value, global::app.type.item.number.@this at, actor.context.@this context)
    {
        var item = await value.Value();
        // a list of the same joins as it is, its rows unread
        if (!Type.Takes(item) && (Type.IsShaped || item?.Type.Is(Type) != true))
            return await new global::app.type.schema.make.@this(context).Add(this, value, at >= 0 && at <= Count ? at.ToInt32() : CountRaw);
        return context.Ok(item != null ? item.Enroll(this, value, at, context) : Place(value.Copy(context), at));
    }

    /// <summary>A list enrolls in another as one chunk that reads its elements in place. O(log n).</summary>
    internal override @this Enroll(@this into, Data carrier, global::app.type.item.number.@this at, actor.context.@this context)
        => into.Place(this, at, context);

    /// <summary>A list spreads its elements, each spreading itself — a nested list's elements are lifted in
    /// its place, however deep. O(n log n) once: a pass over every element, however deep, an add each.</summary>
    internal override async System.Threading.Tasks.ValueTask<@this> Spread(@this into, Data carrier, actor.context.@this context)
    {
        foreach (var element in Items(context))
            into = await element.Value() is { } item ? await item.Spread(into, element, context) : into.Add(element);
        return into;
    }

    // The list with an element, or another list as one chunk, at a position in it — else at the end. O(log n).
    internal @this Place(Data element, global::app.type.item.number.@this at)
        => at >= 0 && at <= Count ? Insert(at, element) : Add(element);

    private @this Place(@this other, global::app.type.item.number.@this at, actor.context.@this context)
        => Taking(other, context, out var rows).Change(held => at >= 0 && at <= Count
            ? held.Inserted(at.ToInt32(), rows) : new Edit(held.Items.Count, 0, rows: rows));

    /// <summary>The list with the element at <paramref name="index"/> become <paramref name="value"/> (pointing at its
    /// current instance), made what the list says its rows are — an index outside the list is IndexOutOfRange, a value that
    /// doesn't fit the error. O(log n).</summary>
    public async System.Threading.Tasks.Task<Data> SetAt(global::app.type.item.number.@this index, Data value,
        actor.context.@this context)
    {
        // compared as a plain number, which any index fits in: a number of plang's is made of each side otherwise
        if (index.ToDouble() is not (>= 0 and var place) || place >= CountRaw) return OutOfRange(index, context);
        var at = index.ToInt32();
        var item = await value.Value();
        if (!Type.Takes(item)) return await new global::app.type.schema.make.@this(context).Set(this, at, value);
        return context.Ok(SetAt(at, new Data(value.Name, item, value.Type, context: context)));
    }

    /// <summary>The list without the element at <paramref name="at"/> when one is given (-1 is none) — outside the
    /// list is IndexOutOfRange — else without the first element equal to <paramref name="value"/>. At a position:
    /// O(log n); by value: O(n) once, up to the element found.</summary>
    public async System.Threading.Tasks.Task<Data> Remove(Data value, global::app.type.item.number.@this at,
        actor.context.@this context)
    {
        if (at >= Count) return OutOfRange(at, context);
        return context.Ok(Typed(RemoveAt(at >= 0 ? at : await Index(value))));
    }

    /// <summary>
    /// The elements in order, through THE comparison entry — so `sort` and `if a &gt; b` agree, and nulls sort
    /// last. Each element is its own key, or its <paramref name="by"/> field (`sort %people% by "age"`); equal
    /// keys keep their order. Two-phase: every key is resolved through the door first (async — all I/O lands
    /// there), then the keys in hand are ordered. Elements that have no order between them are an error. A new
    /// list, born through its type; this one is unchanged. One pass reads every element's key (O(n)), then the keys
    /// are ordered (O(n log n)).
    /// </summary>
    public async System.Threading.Tasks.Task<Data> Sort(global::app.type.item.text.@this? by,
        global::app.type.item.@bool.@this descending, actor.context.@this context)
    {
        var name = by?.ToString();
        // each row beside what it is ordered by; the element read from it is let go
        var keys = new List<(Data Key, object? Value, object? Row)>();
        // the field names seen, kept only while no element has the field (they name a misspelling's neighbours)
        HashSet<string>? known = name == null ? null : new(StringComparer.OrdinalIgnoreCase);
        foreach (var (row, element) in Each(context))
        {
            var key = element;
            if (name != null)
            {
                var item = await element.Value();
                var field = item == null ? null : await item.Field(name, context);
                if (field != null) known = null;
                else known?.UnionWith(item?.Fields ?? []);
                key = field ?? await element.Get(name);
            }
            keys.Add((key, await key.Value(), row));
        }
        // a field no element has is a misspelling, an error naming it — as Where answers — never the list back
        // unchanged
        if (known != null && keys.Count > 0) return NoField(name!, known, context);
        try
        {
            var sorted = await Sort(keys, async (a, b) =>
            {
                int c = await OrderOf(a.Key, b.Key, a.Value, b.Value);
                return descending.Value ? -c : c;
            });
            return await Answer(Some(System.Collections.Immutable.ImmutableList.CreateRange(sorted.Select(key => key.Row)), context), context);
        }
        catch (global::app.data.IncomparableException ex)
        {
            return context.Error(new global::app.error.ValidationError(ex.Message));
        }
    }

    /// <summary>The elements with their duplicates dropped (the first of each kept) — equal through the one
    /// compare path, so equivalent dicts collapse to one. A new list, born through its type. One pass, each element
    /// compared with those kept: O(n·k) compares, k the distinct elements — the compare path has no hash.</summary>
    public async System.Threading.Tasks.Task<Data> Unique(actor.context.@this context)
    {
        var elements = new List<Data>();
        var rows = System.Collections.Immutable.ImmutableList.CreateBuilder<object?>();
        foreach (var (row, element) in Each(context))
        {
            var seen = false;
            foreach (var k in elements)
                if (await element.Compare(k) == global::app.data.Comparison.Equal) { seen = true; break; }
            if (seen) continue;
            elements.Add(element);
            rows.Add(row);
        }
        return await Answer(Some(rows.ToImmutable(), context), context);
    }

    /// <summary>The elements with every nested list's elements lifted in its place, however deep; any other
    /// element kept as it is. A new list, born through its type. O(n log n) once (Spread).</summary>
    public async System.Threading.Tasks.Task<Data> Flatten(actor.context.@this context)
    {
        var flat = await Spread(new @this(context.App.type.list["list"]), context.Ok(this), context);
        return await Answer(Of(flat.Laid, context), context);
    }

    /// <summary>The elements grouped by their <paramref name="key"/> field, in first-seen order: a list of
    /// <c>{key, items}</c>, each <c>items</c> what <paramref name="each"/> answers for the group's elements (they
    /// as they are, or a query's parts after the group). A key that didn't resolve is its own answer; so is a
    /// group's failure. A new list, born through its type. O(n) once over the elements, then once over the groups.</summary>
    public async System.Threading.Tasks.Task<Data> Group(global::app.type.item.text.@this key,
        System.Func<@this, System.Threading.Tasks.Task<Data>> each, actor.context.@this context)
    {
        var buckets = new Dictionary<string, System.Collections.Immutable.ImmutableList<object?>.Builder>();
        var order = new List<string>();
        foreach (var (row, element) in Each(context))
        {
            var field = await element.Get(key.ToString());
            var value = field.IsInitialized ? await field.Value() : null;
            if (field.Error is { } failed) return context.Error(failed);
            var name = value is null ? "" : await value.Letters(context);
            if (!buckets.TryGetValue(name, out var bucket))
            {
                buckets[name] = bucket = System.Collections.Immutable.ImmutableList.CreateBuilder<object?>();
                order.Add(name);
            }
            bucket.Add(row);
        }
        var groups = new List<Dictionary<string, object?>>();
        foreach (var name in order)
        {
            var items = await each(Some(buckets[name].ToImmutable(), context));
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
    /// naming it; an empty list keeps nothing. An error is the answer. A new list, born through its type. O(n) once: each
    /// element read and judged as it is reached.</summary>
    public override async System.Threading.Tasks.Task<Data> Where(global::app.type.item.text.@this field,
        global::app.data.Operator op, Data value, actor.context.@this context)
    {
        var name = field.ToString();
        // the field names seen, kept only while no element has the field (they name a misspelling's neighbours)
        HashSet<string>? known = new(StringComparer.OrdinalIgnoreCase);
        var judged = false;
        Data? failed = null;
        var kept = System.Collections.Immutable.ImmutableList.CreateBuilder<object?>();
        await foreach (var (row, item, has, holds) in Judged(name, op, value, context))
        {
            judged = true;
            if (has) known = null;
            else known?.UnionWith(item?.Fields ?? []);
            // the first failure is the answer, unless no element has the field at all
            if (failed != null) continue;
            if (!holds.Success) failed = holds;
            else if (holds.ToBoolean()) kept.Add(row);
        }
        if (judged && known != null) return NoField(name, known, context);
        if (failed != null) return failed;
        return await Answer(Some(kept.ToImmutable(), context), context);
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
