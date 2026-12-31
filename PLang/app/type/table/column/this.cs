namespace app.type.table.column;

/// <summary>
/// A table's column — <c>%order!column%</c>. Read alone it is the table's first column, its default one;
/// <c>%order!column.list%</c> is every column, in the table's order. Each is <c>{name, type}</c>: what a dot reads it by,
/// and the type of what is in it.
/// </summary>
[global::app.Attributes.PlangType("column")]
public sealed class @this : global::app.type.item.@this
{
    private readonly table.@this _table;

    /// <summary>The column of <paramref name="table"/>, born holding the app's <paramref name="type"/> for it.</summary>
    internal @this(table.@this table, global::app.type.@this type) : base(type) => _table = table;

    /// <summary>A table's own node, never LLM vocabulary — kept out of the catalog.</summary>
    public static bool Internal => true;

    /// <summary>Every column, in order.</summary>
    [global::app.LlmBuilder]
    public global::app.type.item.list.@this list(global::app.actor.context.@this context)
        => new(_table.Column.Select(column => One(column, context)), context.App.type.list["list"]);

    /// <summary>Read alone, the first column: the default one.</summary>
    internal override bool IsFinal => false;

    /// <summary>The first column; the null value for a table with none.</summary>
    public override System.Threading.Tasks.ValueTask<global::app.type.item.@this> Value(global::app.data.@this data)
        => new(First is { } first ? One(first, data.Context) : data.Empty);

    /// <summary><c>.list</c> is every column; any other step walks the first.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
        => string.Equals(key, nameof(list), System.StringComparison.OrdinalIgnoreCase)
            ? new global::app.data.@this(key, list(parent.Context), parent: parent)
            : First is { } first ? await One(first, parent.Context).Get(parent, key)
            : parent.Context.NotFound(key);

    /// <summary>A column writes the first one; a table with none writes null.</summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        if (First is { } first) await One(first, writer.Context).Output(writer);
        else writer.Null();
    }

    public override string ToString() => First?.Name ?? "";

    // The table's first column; null for a table with none.
    private global::app.type.property.@this? First => _table.Column.FirstOrDefault();

    // one column as a program reads it
    private static global::app.type.item.dict.@this One(global::app.type.property.@this column, global::app.actor.context.@this context)
        => new(new Dictionary<string, object?>(System.StringComparer.OrdinalIgnoreCase) { ["name"] = column.Name, ["type"] = column.Type },
            context.App.type.list["dict"]);
}
