using System.Collections.Immutable;
using Data = global::app.data.@this;

namespace app.type.table.row;

/// <summary>
/// PLang <c>row</c> value — a row of a table: a dict whose names are the table's columns. It has the columns, never the
/// table, whose other rows would be held for as long as it is.
///
/// <para>A dot is always a column: <c>%order.count%</c> is the column named count, and a name that is no column is an error
/// that names the ones there are. What is the row's own is read with <c>!</c>: <c>%order!count%</c>, <c>%order!key%</c>, and
/// <c>%order!old%</c>, the row as it was before the change an event was handed it for.
/// Setting a name that is no column gives this row alone a column more.</para>
/// </summary>
[global::app.Attributes.PlangType("row")]
public sealed class @this : global::app.type.item.dict.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>It goes by no other name: <c>map</c> is the dict's.</summary>
    public static new IReadOnlyList<string> Alias { get; } = [];

    private readonly column.list.@this _column;

    /// <summary>The row of <paramref name="column"/>, which makes it: a value in each, as <paramref name="entry"/> has them,
    /// each standing where <paramref name="index"/> says. One that was changed has the values it had before in
    /// <paramref name="old"/>. Born holding <paramref name="type"/>, the app's <c>row</c>.</summary>
    internal @this(column.list.@this column, ImmutableList<KeyValuePair<string, object?>> entry,
        ImmutableDictionary<string, int> index, global::app.type.@this type, object?[]? old = null) : base(entry, index, type)
    {
        _column = column;
        _old = old;
    }

    // the values it had before it was changed, each where its column stands; null for one that wasn't
    private readonly object?[]? _old;

    /// <summary>A row passes; nothing else is made one, since only a table's row has columns.</summary>
    public static new @this? Create(object? value, global::app.type.@this? type, Data data)
    {
        if (value is @this row) return row;
        data.Fail(new global::app.error.@this(
            $"%{data.Name}% holds a {(value as global::app.type.item.@this)?.Type.Name ?? value?.GetType().Name ?? "null"}, and a row is not made from it: "
            + "a row is what a table has", "CreateItemDeclined", 400));
        return null;
    }

    /// <summary>A row no other holder's change reaches. O(columns).</summary>
    public override global::app.type.item.@this Copy() => Again(Copied);

    /// <summary>A clone of each value, each through its own Clone. O(columns).</summary>
    protected internal override global::app.type.item.@this Clone() => Again(Cloned);

    // The row of what `each` answers for each of its values.
    private @this Again(Func<object?, object?> each) => _column.Row([.. KeyNames.Select(name => each(Stored(name)))],
        _old == null ? null : Array.ConvertAll(_old, each.Invoke));

    /// <summary>The column <paramref name="key"/>; any other name is an error that names the columns, and says how the row's
    /// own is read.</summary>
    public override ValueTask<Data> Get(Data parent, string key)
    {
        var context = parent.Context;
        if (Get(key, context) is { } value) return new(value);
        if (_column.Missing(key) is { } missing) return new(context.Error(missing));
        var hint = IsKey(key) || IsCount(key) || Listed(key, context) != null
            ? $" What is the row's own is written with !: %{parent.Name}!{key.ToLowerInvariant()}%." : "";
        return new(context.Error(new global::app.error.@this(
            $"%{parent.Name}% (a row) has no column '{key}'. {_column.Sentence}{hint}", "VariableNotFound", 404)));
    }

    /// <summary>How many columns it has, read as <c>%order!count%</c>. No list of members says it, since each of those is read
    /// with a dot, and a dot is a column.</summary>
    public new global::app.type.item.number.@this Count => base.Count;

    /// <summary>What is the row's own, read with <c>!</c>: <c>key</c>, <c>count</c>, <c>old</c> (the row as it was, when it is one
    /// that was changed), and what a dict answers of itself.</summary>
    internal override ValueTask<Data?> Fact(string key, Data parent)
        => IsKey(key) ? base.Fact(key, parent)
            : IsCount(key) ? new(new Data(key, Count, parent: parent))
            : IsOld(key) ? new(new Data(key, _old == null ? null : _column.Row(_old), parent: parent)) : Member(parent, key);

    private static bool IsOld(string key) => string.Equals(key, "old", StringComparison.OrdinalIgnoreCase);

    private static bool IsKey(string key) => string.Equals(key, "key", StringComparison.OrdinalIgnoreCase);

    private static bool IsCount(string key) => string.Equals(key, nameof(Count), StringComparison.OrdinalIgnoreCase);

    /// <summary>The row with <paramref name="value"/> in the column <paramref name="key"/>; a name that is no column is one
    /// more, last, in the row that is answered. O(columns).</summary>
    public override ValueTask<Data> Set(string key, bool isIndex, object? value, global::app.actor.context.@this context)
    {
        // the dict's own change, with what it refuses
        var column = _column.Lay(Set(key, value), context, out object?[] cell);
        return new(context.Ok(column.Row(cell, _old)));
    }
}
