using System.Collections.Immutable;
using Data = global::app.data.@this;

namespace app.type.table;

/// <summary>
/// PLang <c>table</c> value — a list of <c>row</c>s that knows its columns. <c>table</c> names tabular data <em>by shape</em>;
/// <c>csv</c> and <c>xlsx</c> are encodings of it (the reader dispatches on <c>(table, csv)</c>): they say how to read
/// characters nobody has opened, and a table that was read has no kind, as an opened json is a <c>dict</c>.
///
/// <para>A dot is always a column: <c>%order.product%</c> is the first row's, <c>%order[2].product%</c> the third's. What
/// is the table's own is read with <c>!</c>: <c>%order!count%</c>, <c>!first</c>, <c>!last</c>, <c>!random</c>,
/// <c>!all</c>, <c>!column</c>, and <c>!old</c>, the rows an event was handed as they were before. So a column named <c>count</c> never changes what a program reads. A name that is no column
/// is an error, with rows or without. One that is set in a row, or that a row put in the table has, is a column more, the
/// last; the other rows are empty there. It is in the table that is answered, and nowhere else.</para>
///
/// <para>Every list step takes it as the list it is; one that answers some of its rows, or the same in another order,
/// answers a table with its columns.</para>
/// </summary>
[global::app.Attributes.PlangType("table"), global::app.Attributes.Kinds]
[global::app.Attributes.Format("csv", "text/csv")]
public sealed class @this : global::app.type.item.list.@this, global::app.type.item.IEncode<@this>, global::app.type.item.ICreate<@this>
{
    /// <summary>It goes by no other name: <c>array</c> is the list's.</summary>
    public static new IReadOnlyList<string> Alias { get; } = [];

    /// <summary>Table's format (csv) is text: written as text writes.</summary>
    public static System.Threading.Tasks.Task<Data> Encode(System.IO.Stream stream,
        Data data, global::app.actor.context.@this context, global::app.View view,
        System.Text.Encoding? encoding, System.Threading.CancellationToken ct)
        => global::app.type.item.text.@this.Encode(stream, data, context, view, encoding, ct);

    /// <summary>A table passes; nothing else is made one, since only what a table is read from says its columns.</summary>
    public static new @this? Create(object? value, global::app.type.@this? type, Data data)
    {
        if (value is @this table) return table;
        data.Fail(new global::app.error.@this(
            $"%{data.Name}% holds a {(value as global::app.type.item.@this)?.Type.Name ?? value?.GetType().Name ?? "null"}, and a table is not made from it: "
            + "a table is what a csv file or a select answers", "CreateItemDeclined", 400));
        return null;
    }

    /// <summary>The columns in order, each its name and the type of what is in it.</summary>
    internal column.list.@this Column { get; }

    /// <summary>A table of <paramref name="rows"/>, each an array of its values, where <paramref name="column"/> stand, born
    /// holding <paramref name="type"/>, the app's <c>table</c>.</summary>
    internal @this(column.list.@this column, ImmutableList<object?> rows, global::app.type.@this type)
        : base(rows, type) => Column = column;

    /// <summary>A table whose rows are read from <paramref name="rows"/> as they are asked for, each an array of its values,
    /// where <paramref name="column"/> stand.</summary>
    internal @this(column.list.@this column, IEnumerator<object?> rows, global::app.type.@this type)
        : base(new Open(rows), type) => Column = column;

    /// <summary>An empty table, with no columns: what an unopened one is asked by, whether a table has a fact.</summary>
    internal @this(global::app.type.@this type) : this(new([], type.Types!["row"]), ImmutableList<object?>.Empty, type) { }

    private @this(column.list.@this column, Held held, global::app.type.@this type)
        : base(held, type) => Column = column;

    /// <summary>A table holding other rows is a table with its columns too. O(1).</summary>
    private protected override global::app.type.item.list.@this Holding(Held held) => new @this(Column, held, Type);

    /// <summary>Rows of it are a table with its columns, laid out as any that are put in it. O(their values).</summary>
    internal override global::app.type.item.list.@this Of(ImmutableList<object?> rows, global::app.actor.context.@this context)
        => new @this(Column.Lay(rows, context, out var cells), cells, Type);

    // ---- its rows: each kept as its values alone, in an array, where the columns stand, and with those it had before when
    // it is one that was changed. No array leaves the table.

    /// <summary>The row whose values the slot is, made at each read. O(columns).</summary>
    private protected override object? Read(object? slot)
        => slot is row.change change ? Column.Row(change.Cell, change.Old) : Column.Row((object?[])slot!);

    /// <summary>Its rows as they were before they were changed, read as <c>%user!old%</c>: a table with its columns. Null when
    /// none of them has anything old.</summary>
    private @this? Old
    {
        get
        {
            var old = ImmutableList.CreateBuilder<object?>();
            foreach (var slot in base.Lent)
                if (slot is row.change change) old.Add(change.Old);
            return old.Count == 0 ? null : new(Column, old.ToImmutable(), Type);
        }
    }

    /// <summary>Whether it knows how its rows were before they were changed.</summary>
    internal bool HasOld => base.Lent is { IsEmpty: false } rows && rows[0] is row.change;

    /// <summary>Its rows that were changed in the column <paramref name="name"/>, with all their columns; null when none was. A
    /// row that has nothing old isn't among them.</summary>
    internal @this? Changed(string name)
    {
        if (Column.At(name) is not { } at) return null;
        var changed = ImmutableList.CreateBuilder<object?>();
        foreach (var slot in base.Lent)
            if (slot is row.change change && change.Has(at)) changed.Add(change);
        return changed.Count == 0 ? null : new(Column, changed.ToImmutable(), Type);
    }

    /// <summary>Each row that is made, with its array.</summary>
    private protected override IEnumerable<(object? Row, Data Element)> Each(global::app.actor.context.@this context)
    {
        foreach (var cell in base.Lent) yield return (cell, Element(Read(cell), context));
    }

    /// <summary>Some of its arrays are a table with its columns. O(1).</summary>
    private protected override global::app.type.item.list.@this Some(ImmutableList<object?> rows, global::app.actor.context.@this context)
        => new @this(Column, rows, Type);

    /// <summary>Another list holds its rows, each made when it is first asked for.</summary>
    private protected override Held Lent => new Open(Slots().GetEnumerator());

    /// <summary>The array with each of its values made again.</summary>
    private protected override object? Again(object? slot, Func<object?, object?> each)
        => slot is row.change change ? new row.change(Array.ConvertAll(change.Cell, each.Invoke), Array.ConvertAll(change.Old, each.Invoke))
            : Array.ConvertAll((object?[])slot!, each.Invoke);

    /// <summary>A row put in it is its values, laid out by the columns; a name that is no column is one more, last, and the
    /// rows that are there have nothing in it. O(its values).</summary>
    private protected override global::app.type.item.list.@this Taking(object? slot, global::app.actor.context.@this? context, out object? row)
    {
        var column = Column.Lay(slot, context, out var cell);
        row = cell;
        return Of(column);
    }

    /// <summary>Another list's elements are put in as rows, each as one is; one that is no row stops them all. O(its
    /// values).</summary>
    private protected override global::app.type.item.list.@this Taking(global::app.type.item.list.@this other,
        global::app.actor.context.@this? context, out ImmutableList<object?> rows)
        => Of(Column.Lay(other.Slots(), context, out rows));

    // The same rows under `column`, which begin as its own do: the arrays are as they were, and end where they did.
    private @this Of(column.list.@this column) => ReferenceEquals(column, Column) ? this : new(column, base.Lent, Type);

    /// <summary>A column of the first row, whatever its name; else a number is a row's position; any other name is an error
    /// that names the columns, and says how the table's own is read.</summary>
    public override async System.Threading.Tasks.ValueTask<Data> Get(Data parent, string key)
    {
        var context = parent.Context;
        if (Column[key] != null) return First(context) is { } row ? await row.Get(key) : context.NotFound(key);
        if (int.TryParse(key, out var index)) return At(index, context) ?? context.NotFound(key);
        if (Column.Missing(key) is { } missing) return context.Error(missing);

        var hint = IsColumn(key) || Listed(key, context) != null
            ? $" What is the table's own is written with !: %{parent.Name}!{key.ToLowerInvariant()}%." : "";
        return context.Error(new global::app.error.@this(
            $"%{parent.Name}% (a table) has no column '{key}'. {Column.Sentence}{hint}", "VariableNotFound", 404));
    }

    /// <summary>A row is set by its position. A column is read of the first row but set in the row named, so a write to one
    /// is refused, saying how it's written.</summary>
    public override System.Threading.Tasks.ValueTask<Data> Set(string key, bool isIndex, object? value, global::app.actor.context.@this context)
    {
        if (int.TryParse(key, out _) && (isIndex || Column[key] == null)) return base.Set(key, isIndex, value, context);
        var why = Column[key] == null ? $"it has no column '{key}'. {Column.Sentence}"
            : $"the column '{key}' is set in one row, named by its position: [0].{key} is the first row's.";
        return new(context.Error(new global::app.error.@this($"This can't be set on a table: {why}", "CannotSetChild", 400)));
    }

    /// <summary>In brackets a number is a row's position, also when a column is named by one.</summary>
    public override System.Threading.Tasks.ValueTask<Data> Get(Data parent, string key, bool isIndex)
        => isIndex && int.TryParse(key, out var index)
            ? new(At(index, parent.Context) ?? parent.Context.NotFound(key))
            : Get(parent, key);

    // What a list answers of itself is not among a table's members, since each of those is read with a dot, and a dot is a
    // column: it is here without the mark that lists one.

    /// <summary>How many rows it has, read as <c>%order!count%</c>.</summary>
    public new global::app.type.item.number.@this Count => base.Count;

    /// <summary>Its first row, read as <c>%order!first%</c>; null when it has none.</summary>
    public new Data? First(global::app.actor.context.@this context) => base.First(context);

    /// <summary>Its last row, read as <c>%order!last%</c>; null when it has none.</summary>
    public new Data? Last(global::app.actor.context.@this context) => base.Last(context);

    /// <summary>One of its rows, picked at random, read as <c>%order!random%</c>; null when it has none.</summary>
    public new Data? Random(global::app.actor.context.@this context) => base.Random(context);

    /// <summary>The table itself, read as <c>%order!all%</c>.</summary>
    public new System.Threading.Tasks.ValueTask<global::app.type.item.list.@this> All(global::app.actor.context.@this context,
        global::app.type.item.dict.@this? setting = null) => base.All(context, setting);

    /// <summary>What is the table's own, read with <c>!</c>: <c>column</c>, <c>old</c> (its rows as they were, when they are
    /// ones that were changed), and what a list answers of itself (<c>count</c>, <c>first</c>, <c>last</c>, <c>random</c>,
    /// <c>all</c>).</summary>
    internal override async System.Threading.Tasks.ValueTask<Data?> Fact(string key, Data parent)
    {
        if (IsColumn(key)) return new Data(key, new column.@this(this, parent.Context.App.type.list[typeof(column.@this)]), parent: parent);
        if (string.Equals(key, nameof(Old), System.StringComparison.OrdinalIgnoreCase)) return new Data(key, Old, parent: parent);
        return Listed(key, parent.Context) is { } member ? await member.Read(this, parent) : null;
    }

    // The member `key` of what a list lists.
    private new global::app.type.property.@this? Listed(string key, global::app.actor.context.@this context)
        => context.App.type.list.Member(typeof(global::app.type.item.list.@this))
            .FirstOrDefault(member => string.Equals(member.Name, key, System.StringComparison.OrdinalIgnoreCase));

    private static bool IsColumn(string key) => string.Equals(key, nameof(column), System.StringComparison.OrdinalIgnoreCase);

    /// <summary>In plang's own format it writes its columns' names beside its rows, each row as the object it is: rows alone
    /// can't say the columns of a table that has none.</summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.item.wire.kind.plang.Writer writer)
    {
        writer.BeginObject();
        writer.Name("headers");
        writer.BeginArray(Column.Count);
        foreach (var column in Column) writer.String(column.Name);
        writer.EndArray();
        writer.Name("rows");
        writer.BeginArray(Known);
        foreach (var row in Items(writer.Context)) await row.Peek().Output(writer);
        writer.EndArray();
        writer.EndObject();
    }
}
