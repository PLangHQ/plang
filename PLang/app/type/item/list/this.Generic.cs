namespace app.type.item.list;

/// <summary>
/// Typed view of a native list — <c>list&lt;T&gt;</c>, where <c>T : item</c> is the element
/// type. A thin subclass of the (untyped) <see cref="@this"/>: it adds NO storage or behavior,
/// only the element-type tag so a slot can declare <c>Data&lt;list&lt;LlmMessage&gt;&gt;</c> and
/// the builder reads the element type intrinsically (no separate attribute). The element type
/// is the single source of truth — it lives in the type, not beside it.
///
/// Runtime instances are produced by the conversion catalog (As&lt;list&lt;T&gt;&gt;), which builds
/// a <c>list&lt;T&gt;</c> from raw and converts each element to T. Everything else — serializer,
/// navigators, comparison, <c>is app.type.item.list.@this</c> checks — sees the non-generic base.
/// </summary>
public class @this<T> : @this, global::app.type.item.ICreate<@this<T>>
    where T : global::app.type.item.@this, global::app.type.item.ICreate<T>
{
    /// <summary>A typed list holds the app's <c>{list, T}</c> type its maker hands it (<c>list&lt;goal&gt;</c>); a list of
    /// any item (<c>list&lt;item&gt;</c>) holds the plain list's.</summary>
    public @this(global::app.type.@this type) : base(type) { }
    public @this(System.Collections.Generic.IEnumerable<global::app.data.@this> items, global::app.type.@this type) : base(items, type) { }
    public @this(System.Collections.Generic.IEnumerable<global::app.type.item.@this> values, global::app.type.@this type) : base(values, type) { }

    /// <summary>The typed items — INTERNAL, the engine face a node subclass runs/walks (a
    /// <c>list&lt;action&gt;</c>'s <c>Run</c>, a <c>list&lt;step&gt;</c>'s sequence). NOT public:
    /// outside code tells the graph (run/wire/walk) or navigates it as values (the Data face,
    /// <c>Items(context)</c>), it never harvests the stored values. The read/parse seam stores
    /// the typed <typeparamref name="T"/> directly, so no context is needed to read them.</summary>
    internal System.Collections.Generic.IEnumerable<T> Items()
    {
        foreach (var slot in Slots()) yield return (T)(slot is global::app.data.@this d ? d.Peek() : slot)!;
    }

    /// <summary>The typed item at a flattened index — INTERNAL, the engine positional face
    /// (snapshot restore's <c>liveStep.Action[i]</c>, build validation's <c>goal.Step[i]</c>). Public
    /// index navigation still rides the Data-row face (<c>At</c>); this is the same-assembly typed
    /// door.</summary>
    internal T this[int index] => (T)(Slot(index)
        ?? throw new System.IndexOutOfRangeException($"index {index} is out of range for a list of {CountRaw}"));

    /// <summary>Program-node birth — a graph node (action.list / step.list) is
    /// shared across runs, so it stores no context. The elements ride as typed items in the backing.</summary>
    protected @this(System.Collections.Generic.List<object?> backing, global::app.type.@this type) : base(backing, type) { }

    /// <summary>Born without a type — the type list alone (see the base overload).</summary>
    private protected @this(System.Collections.Generic.List<object?> backing) : base(backing) { }

    /// <summary>Adopt another list's rows — the value→slot materialization (see the base overload).</summary>
    protected @this(global::app.type.item.list.@this source, global::app.type.@this type) : base(source, type) { }

    // A list<T> over rows already made.
    private protected @this(System.Collections.Immutable.ImmutableList<object?> rows, global::app.type.@this type) : base(rows, type) { }

    // A list<T> over rows already made, with what is known of them.
    private protected @this(Held held, global::app.type.@this type) : base(held, type) { }

    /// <summary>A <c>list&lt;T&gt;</c> holding other rows is a <c>list&lt;T&gt;</c> too. O(1).</summary>
    private protected override global::app.type.item.list.@this Holding(Held held) => new @this<T>(held, Type);

    /// <summary>Value-membership typed to the element — because the parameter is
    /// <typeparamref name="T"/>, a caller can pass what converts to T (e.g. a bare
    /// <c>string</c> to a <c>list&lt;text&gt;</c>: <c>Contains("http")</c> lifts via
    /// <c>text</c>'s own <c>string</c> operator). Routes through the base membership.</summary>
    public async System.Threading.Tasks.ValueTask<global::app.type.item.@bool.@this> Contains(T value, global::app.actor.context.@this context)
        => await Contains(new global::app.data.@this("", value, context: context));

    /// <summary>A <c>list&lt;T&gt;</c> is a RE-TAG of a list, not an element walk: wrap the
    /// list's rows as-is. Each row converts to <typeparamref name="T"/> only when taken out
    /// (<c>row.Value&lt;T&gt;()</c>) — O(1) here, no per-element conversion.</summary>
    public static new @this<T>? Create(object? value, global::app.type.@this? type, global::app.data.@this data)
    {
        // a list whose rows are of another kind (a list of int asked as a list of decimal) is re-tagged as any other
        if (value is @this<T> already && (type?.Element is not { kind.IsEmpty: false } || already.Type.Is(type))) return already;
        // the app's {list, T} type, or the one asked for where T's class doesn't say all of it (a list of lists of number),
        // with the template a re-tagged list carries
        global::app.type.@this Of(global::app.type.item.template.kind.@this? template)
        {
            if (type is { IsNested: true }) return new(type.Family, type.kind, type.Strict, template);
            var types = data.Context.App.type.list;
            var list = types[typeof(global::app.type.item.list.@this)];
            if (typeof(T) == typeof(global::app.type.item.@this)) return list.Kinded(null, template);
            // a T with a kind is more than its name: a choice's is its set
            var row = types[typeof(T)];
            return row.kind.IsEmpty ? list.Kinded(NameOf(typeof(T)), template) : new(list, list.kind.Coin(row), false, template);
        }
        if (value is @this list) return new @this<T>(list, Of(list.Type.Template));
        // A raw container lifts to a base list first, then re-tags; one value is a list of one, as the list's reader
        // reads it.
        return global::app.type.item.@this.Create((value as global::app.type.item.@this)?.Clr<object>() ?? value, data.Context) switch
        {
            @this lifted => new @this<T>(lifted, Of(lifted.Type.Template)),
            { IsNull: false } one => new @this<T>(new[] { one }, Of(null)),
            _ => null,
        };
    }

    /// <summary>A raw slot is made a <typeparamref name="T"/> at each read (<c>"a.txt"</c> in a <c>list&lt;path&gt;</c>
    /// is a path; a dict in a <c>list&lt;permission&gt;</c> a permission), through <typeparamref name="T"/>'s own birth, as
    /// the type the list says its rows are (a <c>duration&lt;iso&gt;</c>). Nothing fires: the list's birth is the event, its
    /// elements are part of it. A slot that is already a <typeparamref name="T"/> of the rows' kind, or a Data that carries its own type, is the
    /// plain list's element; a value that makes no <typeparamref name="T"/> fails where it is read. A list of any item makes
    /// nothing of its own.</summary>
    private protected override global::app.data.@this Element(object? slot, global::app.actor.context.@this context)
    {
        if (typeof(T) == typeof(global::app.type.item.@this) || slot is null or global::app.data.@this || slot is T row && IsOfKind(row))
            return base.Element(slot, context);
        // a raw value is its plang value first (a string is a text), which T is made from
        var value = slot as global::app.type.item.@this ?? global::app.type.item.@this.Create(slot, context);
        var born = new global::app.data.@this("", value, context: context);
        try
        {
            if (T.Create(value, Type.Element, born) is { } element) return new global::app.data.@this("", element, context: context);
        }
        catch (global::app.error.DeclinedException declined) { return context.Error(declined.Error); }
        return born.Success
            ? context.Error(new global::app.error.@this(
                $"{value} is no {(global::app.type.item.@this.NameOf(typeof(T)))}: the list holds only those.", "CreateItemDeclined", 400))
            : born;

        // a leaf is of the kind the list says its rows are (a long in a list of int is not); any other value is held as it is
        bool IsOfKind(T row) => !row.IsLeaf || Type.Element is not { kind.IsEmpty: false } element || row.Type.Is(element);
    }

    /// <summary>A row that is a plang value but no <typeparamref name="T"/> yet is made one by the birth T has with no type
    /// and no context (a text in a list&lt;message&gt; is the user's message), then lowers itself. A raw C# slot, and a row
    /// of a T that is only born with its type (a guid, a datetime), lowers as what it is held as.</summary>
    private protected override object? Lower(object? slot, System.Type type)
        => base.Lower((slot is global::app.data.@this data ? data.Peek() : slot) is global::app.type.item.@this row and not T
                && T.Create(row) is { } element ? element : slot, type);

    /// <summary>A typed list is made from any list: a list<typeparamref name="T"/> passes through, another is
    /// re-tagged.</summary>
    public static bool Takes(global::app.type.@this other) => other.Is("list");

    /// <summary>The members <paramref name="step"/> can name, as the decider is offered them — a collection that knows
    /// which of its members are reachable from a step answers them; any other offers none.</summary>
    internal virtual System.Threading.Tasks.ValueTask<System.Collections.Generic.IReadOnlyList<global::app.type.item.@this>> Offers(global::app.goal.step.@this step)
        => new([]);

    /// <summary>Walks the items, one at a time — the ones held. A list that loads its items (goal's) reads
    /// each as the walk reaches it, so a walk that stops early (the type's <c>Get(key)</c>) reads no
    /// further. With no asker: the app's own walk.</summary>
    internal virtual async System.Collections.Generic.IAsyncEnumerable<T> Walk()
    {
        foreach (var item in Items()) yield return item;
        await System.Threading.Tasks.Task.CompletedTask;
    }

    /// <summary>Walks the items as <paramref name="context"/>'s actor asks for them; <paramref name="setting"/>
    /// as <see cref="All"/>. A list with no setting class walks the same for every asker.</summary>
    internal virtual System.Collections.Generic.IAsyncEnumerable<T> Walk(global::app.type.item.dict.@this? setting,
        global::app.actor.context.@this context) => Walk();

    /// <summary>Every item, as a list: the asker's walk gathered.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.type.item.list.@this> All(global::app.actor.context.@this context,
        global::app.type.item.dict.@this? setting = null)
    {
        // A plain list<T> with no setting filters nothing: it is its own "all".
        bool unfiltered = setting is null && GetType() == typeof(@this<T>);
        if (unfiltered) return this;

        var every = System.Collections.Immutable.ImmutableList.CreateBuilder<object?>();
        await foreach (var item in Walk(setting, context)) every.Add(item);
        return new @this<T>(every.ToImmutable(), context.App.type.list[typeof(@this<T>)]);
    }
}
