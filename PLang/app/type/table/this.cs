using System.Collections.Immutable;
using Data = global::app.data.@this;

namespace app.type.table;

/// <summary>
/// PLang <c>table</c> value — a list of rows that knows its columns. <c>table</c> names tabular data <em>by shape</em>;
/// <c>csv</c> and <c>xlsx</c> are encodings of it (the reader dispatches on <c>(table, csv)</c>): they say how to read
/// characters nobody has opened, and a table that was read has no kind, as an opened json is a <c>dict</c>.
///
/// <para>A dot is always a column: <c>%order.product%</c> is the first row's, <c>%order[2].product%</c> the third's. What
/// is the table's own is read with <c>!</c>: <c>%order!count%</c>, <c>!first</c>, <c>!last</c>, <c>!random</c>,
/// <c>!all</c>, <c>!column</c>. So a column named <c>count</c> never changes what a program reads. A name that is no column
/// is an error, with rows or without.</para>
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

    // How many columns an error names.
    private const int Most = 20;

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
    internal global::app.type.property.list.@this Column { get; }

    /// <summary>A table of <paramref name="rows"/>, each a dict keyed by <paramref name="column"/>, born holding
    /// <paramref name="type"/>, the app's <c>table</c>.</summary>
    internal @this(global::app.type.property.list.@this column, ImmutableList<object?> rows, global::app.type.@this type)
        : base(rows, type) => Column = column;

    /// <summary>A table whose rows are read from <paramref name="rows"/> as they are asked for, each a dict keyed by
    /// <paramref name="column"/>.</summary>
    internal @this(global::app.type.property.list.@this column, IEnumerator<object?> rows, global::app.type.@this type)
        : base(new Open(rows), type) => Column = column;

    /// <summary>An empty table, with no columns: what an unopened one is asked by, whether a table has a fact.</summary>
    internal @this(global::app.type.@this type) : this(new(), ImmutableList<object?>.Empty, type) { }

    private @this(global::app.type.property.list.@this column, Held held, global::app.type.@this type)
        : base(held, type) => Column = column;

    /// <summary>A table holding other rows is a table with its columns too. O(1).</summary>
    private protected override global::app.type.item.list.@this Holding(Held held) => new @this(Column, held, Type);

    /// <summary>Some of its rows are a table with its columns. O(1).</summary>
    internal override global::app.type.item.list.@this Of(ImmutableList<object?> rows, global::app.actor.context.@this context)
        => new @this(Column, rows, Type);

    /// <summary>A row is a dict with none but the table's columns; anything else is refused.</summary>
    protected override void Admit(object? slot)
    {
        var names = (slot is Data data ? data.Peek() : slot) switch
        {
            global::app.type.item.dict.@this row => row.KeyNames,
            IDictionary<string, object?> row => row.Keys,
            _ => throw Refused("a table's row is a dict"),
        };
        foreach (var name in names)
            if (Column[name] == null) throw Refused($"the table has no column '{name}'");

        global::app.error.AppException Refused(string why)
            => new(new global::app.error.@this($"This can't be a row: {why}. {Sentence}", "RowRefused", 400));
    }

    /// <summary>Another list's elements join as rows, each as one does. O(its count).</summary>
    protected override void Admit(global::app.type.item.list.@this other)
    {
        foreach (var slot in other.Slots()) Admit(slot);
    }

    /// <summary>A column of the first row, whatever its name; else a number is a row's position; any other name is an error
    /// that names the columns, and says how the table's own is read.</summary>
    public override async System.Threading.Tasks.ValueTask<Data> Get(Data parent, string key)
    {
        var context = parent.Context;
        if (Column[key] != null) return First(context) is { } row ? await row.Get(key) : context.NotFound(key);
        if (int.TryParse(key, out var index)) return At(index, context) ?? context.NotFound(key);

        var hint = IsColumn(key) || Listed(key, context) != null
            ? $" What is the table's own is written with !: %{parent.Name}!{key.ToLowerInvariant()}%." : "";
        return context.Error(new global::app.error.@this(
            $"%{parent.Name}% (a table) has no column '{key}'. {Sentence}{hint}", "VariableNotFound", 404));
    }

    /// <summary>A row is set by its position. A column is read of the first row but set in the row named, so a write to one
    /// is refused, saying how it's written.</summary>
    public override System.Threading.Tasks.ValueTask<Data> Set(string key, bool isIndex, object? value, global::app.actor.context.@this context)
    {
        if (int.TryParse(key, out _) && (isIndex || Column[key] == null)) return base.Set(key, isIndex, value, context);
        var why = Column[key] == null ? $"it has no column '{key}'. {Sentence}"
            : $"the column '{key}' is set in one row, named by its position: [0].{key} is the first row's.";
        return new(context.Error(new global::app.error.@this($"This can't be set on a table: {why}", "CannotSetChild", 400)));
    }

    /// <summary>In brackets a number is a row's position, also when a column is named by one.</summary>
    public override System.Threading.Tasks.ValueTask<Data> Get(Data parent, string key, bool isIndex)
        => isIndex && int.TryParse(key, out var index)
            ? new(At(index, parent.Context) ?? parent.Context.NotFound(key))
            : Get(parent, key);

    /// <summary>What is the table's own, read with <c>!</c>: <c>column</c>, and what a list answers of itself
    /// (<c>count</c>, <c>first</c>, <c>last</c>, <c>random</c>, <c>all</c>).</summary>
    internal override System.Threading.Tasks.ValueTask<Data?> Fact(string key, Data parent)
        => IsColumn(key)
            ? new(new Data(key, new column.@this(this, parent.Context.App.type.list[typeof(column.@this)]), parent: parent))
            : Member(parent, key);

    private static bool IsColumn(string key) => string.Equals(key, nameof(column), System.StringComparison.OrdinalIgnoreCase);

    // The sentence an error names the columns in.
    private string Sentence => Column.Count == 0 ? "It has no columns."
        : $"Its columns are {string.Join(", ", Column.Take(Most).Select(column => column.Name))}{(Column.Count > Most ? $", and {Column.Count - Most} more" : "")}.";

    /// <summary>In plang's own format it writes its columns' names beside its rows, each row as the dict it is: rows alone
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
