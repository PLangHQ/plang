using System.Collections;
using System.Collections.Immutable;
using Data = global::app.data.@this;
using Property = global::app.type.property.@this;

namespace app.type.table.column.list;

/// <summary>
/// The columns of a table, in order, each its name and the type of what is in it. They never change: a column more makes
/// new ones, so whoever holds these has the columns they had. A name is there once, capitals aside. A row's values lie in
/// an array, each where its column stands; all the rows share the columns.
/// </summary>
internal sealed class @this : IReadOnlyList<Property>
{
    // How many columns an error names.
    private const int Most = 20;

    private readonly ImmutableArray<Property> _column;

    // where each name stands
    private readonly ImmutableDictionary<string, int> _index;

    // the app's type for a row
    private readonly global::app.type.@this _row;

    // the names whoever made the rows had no value for, each with why
    private readonly IReadOnlyDictionary<string, global::app.error.@this>? _missing;

    /// <summary>The columns <paramref name="column"/>, a name that has come before left out; each row of them is born holding
    /// <paramref name="row"/>, the app's <c>row</c>. A name in <paramref name="missing"/> is no column here, and whoever reads it
    /// is told why.</summary>
    internal @this(IEnumerable<Property> column, global::app.type.@this row, IReadOnlyDictionary<string, global::app.error.@this>? missing = null)
    {
        _missing = missing;
        var index = ImmutableDictionary.CreateBuilder<string, int>(StringComparer.OrdinalIgnoreCase);
        var kept = ImmutableArray.CreateBuilder<Property>();
        foreach (var each in column)
            if (index.TryAdd(each.Name, kept.Count)) kept.Add(Named(each));
        _column = kept.ToImmutable();
        _index = index.ToImmutable();
        _row = row;
    }

    private @this(ImmutableArray<Property> column, ImmutableDictionary<string, int> index, global::app.type.@this row,
        IReadOnlyDictionary<string, global::app.error.@this>? missing)
    {
        _missing = missing;
        _column = column;
        _index = index;
        _row = row;
    }

    public int Count => _column.Length;

    public Property this[int at] => _column[at];

    /// <summary>The column named <paramref name="name"/>; null when there is none.</summary>
    internal Property? this[string name] => At(name) is { } at ? _column[at] : null;

    /// <summary>Where the column named <paramref name="name"/> stands; null when there is none.</summary>
    internal int? At(string name) => _index.TryGetValue(name, out var at) ? at : null;

    /// <summary>Why there is no column <paramref name="name"/> when whoever made the rows had no value for it; null for any other
    /// name.</summary>
    internal global::app.error.@this? Missing(string name) => _missing?.GetValueOrDefault(name);

    // `column`, when its name is one a column may have: a row is written as an object, and `@schema` in one says what the
    // object is.
    private Property Named(Property column)
        => string.Equals(column.Name, Data.WireSchema, StringComparison.OrdinalIgnoreCase)
            ? throw new global::app.error.DeclinedException(new global::app.error.@this(
                $"A column can't be named {Data.WireSchema}: plang keeps that name for itself. Give the column another one.", "ReservedKey", 400))
            : column;

    /// <summary>Puts <paramref name="value"/> in <paramref name="cell"/>, a row's values, where the column
    /// <paramref name="name"/> stands. The answer is these columns, or, when none has that name, these and one more, last,
    /// of <paramref name="type"/>, for which <paramref name="cell"/> is made longer.</summary>
    internal @this Put(string name, global::app.type.@this type, object? value, ref object?[] cell)
    {
        var column = this;
        if (At(name) is not { } at)
        {
            at = Count;
            column = new(_column.Add(Named(new Property { Name = name, Type = type })), _index.Add(name, at), _row, _missing);
        }
        if (at >= cell.Length) Array.Resize(ref cell, column.Count);
        cell[at] = value;
        return column;
    }

    /// <summary>The row whose values are <paramref name="cell"/>, each where its column stands. One that is shorter than the
    /// columns is empty in the rest. <paramref name="old"/> is what they were, of a row that was changed. O(columns).</summary>
    internal row.@this Row(object?[] cell, object?[]? old = null)
    {
        var entry = new KeyValuePair<string, object?>[_column.Length];
        for (var at = 0; at < entry.Length; at++) entry[at] = new(_column[at].Name, at < cell.Length ? cell[at] : null);
        return new(this, ImmutableList.Create<KeyValuePair<string, object?>>(entry.AsSpan()), _index, _row, old);
    }

    /// <summary>The row <paramref name="slot"/> is, laid out by these columns: its values are <paramref name="cell"/>, each
    /// where its column stands. The answer is these, and one more for each name it has and they don't, of its value's type;
    /// a value that is empty says no type. A value that says nothing beside itself is kept as itself; one with a signature
    /// or a property of its own keeps them. O(its values).</summary>
    internal @this Lay(object? slot, global::app.actor.context.@this? context, out object?[] cell)
    {
        context = (slot as Data)?.Context ?? context
            ?? throw new InvalidOperationException("a table opens what is put in it, so its maker hands a context");
        var row = slot is Data data ? data.Peek() : global::app.type.item.@this.Create(slot, context);
        if (row.IsSequence || row.Rows(context) is not { } values)
            throw new global::app.error.AppException(new global::app.error.@this(
                $"This can't be a row: a table's row is a dict, each value under its column's name. {Sentence}", "RowRefused", 400));

        var column = this;
        cell = new object?[Count];
        foreach (var value in values)
            column = column.Put(value.Name, value.Type.IsNull ? context.App.type.list["item"] : value.Type,
                value is { Carried: null, Signature: null, Success: true, IsInitialized: true } ? value.Peek() : value, ref cell);
        return column;
    }

    /// <summary>As <see cref="Lay(object?, global::app.actor.context.@this?, out object?[])"/>, for each of
    /// <paramref name="slots"/>, whose values are <paramref name="cells"/>.</summary>
    internal @this Lay(IEnumerable<object?> slots, global::app.actor.context.@this? context, out ImmutableList<object?> cells)
    {
        var column = this;
        var taken = ImmutableList.CreateBuilder<object?>();
        foreach (var slot in slots)
        {
            column = column.Lay(slot, context, out object?[] cell);
            taken.Add(cell);
        }
        cells = taken.ToImmutable();
        return column;
    }

    /// <summary>The sentence an error names the columns in.</summary>
    internal string Sentence => Count == 0 ? "It has no columns."
        : $"Its columns are {string.Join(", ", this.Take(Most).Select(column => column.Name))}{(Count > Most ? $", and {Count - Most} more" : "")}.";

    public IEnumerator<Property> GetEnumerator() => ((IEnumerable<Property>)_column).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
