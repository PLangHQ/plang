namespace app.module.db.table.column.list;

using Schema = app.module.db.schema.table.@this;

/// <summary>The columns of a table, by their names: <c>%!db.table["users"].column["phone"]%</c>. A name that is none of them is an
/// error that says those there are, and so is one whose value no event can be told of.</summary>
public sealed class @this : global::app.type.item.@this, global::app.module.on.IRefusing
{
    /// <summary>plang keeps it for itself: no step names it as a type.</summary>
    public static bool Internal => true;

    /// <summary>The table they are in.</summary>
    internal table.@this Table { get; }

    private readonly IReadOnlyList<Schema> _schema;
    // the type of each
    private readonly global::app.type.@this _type;
    // each column that was asked for, made once: as many as the table has
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, column.@this> _column = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Those of <paramref name="table"/>, which is as <paramref name="schema"/> has it in each data source it is in; none
    /// where that isn't known.</summary>
    internal @this(table.@this table, IReadOnlyList<Schema> schema, app.@this app) : base(app.type.list[typeof(@this)])
    {
        Table = table;
        _schema = schema;
        _type = app.type.list[typeof(column.@this)];
    }

    /// <summary>The column <paramref name="name"/>, which the database says is there.</summary>
    internal column.@this this[string name] => _column.GetOrAdd(name, static (each, columns) => new(each, false, columns.Table, columns._type), this);

    /// <summary>A name in brackets is a column's.</summary>
    public override ValueTask<data.@this> Get(data.@this parent, string key, bool isIndex)
    {
        var context = parent.Context;
        var column = _schema.SelectMany(table => table.Column).Where(column => string.Equals(column.Name, key, StringComparison.OrdinalIgnoreCase)).ToList();
        if (column.Count == 0 && _schema.Count > 0)
            return new(context.Error(new Error($"There is no column {key} in {Table.Name}: {string.Join("; ", _schema.Select(table => table.Sentence))}.", "ColumnNotFound", 404)));
        if (column.Exists(each => !each.IsStored))
            return new(context.Error(new Error($"No event can be on the column {key} of {Table.Name}: it is worked out each time it is read, so nobody can tell whether it changed. "
                + "Write stored after it in Setup, and the database keeps it.", "ColumnNotStored", 400)));
        return new(new data.@this(key, new column.@this(key, column.Exists(each => each.IsComputed), Table, _type), parent: parent));
    }

    /// <summary>So is one after a dot: they have nothing of their own, and no moments.</summary>
    public override ValueTask<data.@this> Get(data.@this parent, string key) => Get(parent, key, true);

    public override bool IsLeaf => false;

    /// <summary>They are the table's own, so whoever copies what holds them has the same.</summary>
    protected internal override global::app.type.item.@this Clone() => this;

    public override string ToString() => $"{Table}.column";
}
