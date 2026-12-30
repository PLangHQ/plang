using System.Collections.Immutable;

namespace app.type.table.row;

/// <summary>
/// How a table's rows are made: a value is put in each column, and the row is a dict of them. All of them share the
/// columns' names and where each stands, so what is a row's own is its values. For one maker at a time.
/// </summary>
internal sealed class @this
{
    private readonly global::app.type.@this _type;
    private readonly ImmutableDictionary<string, int> _index;
    // the row being filled, and where in it each column's value goes
    private readonly KeyValuePair<string, object?>[] _entry;
    private readonly int[] _place;

    /// <summary>For rows of the columns <paramref name="name"/>, each row born holding <paramref name="type"/>, the app's
    /// dict. A column whose name another has too, capitals aside, is that one's: the last value put there is the row's.</summary>
    internal @this(IReadOnlyList<string> name, global::app.type.@this type)
    {
        _type = type;
        _place = new int[name.Count];
        var index = ImmutableDictionary.CreateBuilder<string, int>(StringComparer.OrdinalIgnoreCase);
        var entry = new List<KeyValuePair<string, object?>>(name.Count);
        for (var i = 0; i < name.Count; i++)
        {
            if (!index.TryGetValue(name[i], out _place[i]))
            {
                index.Add(name[i], _place[i] = entry.Count);
                entry.Add(new(name[i], null));
            }
        }
        _index = index.ToImmutable();
        _entry = entry.ToArray();
    }

    /// <summary>What the row has in the column at <paramref name="column"/>.</summary>
    internal object? this[int column]
    {
        set => _entry[_place[column]] = new(_entry[_place[column]].Key, value);
    }

    /// <summary>Nothing in any column: for a row that may not be given a value in each, and so that nothing of the row before
    /// is held.</summary>
    internal void Clear()
    {
        for (var i = 0; i < _entry.Length; i++) _entry[i] = new(_entry[i].Key, null);
    }

    /// <summary>The row as it's filled now.</summary>
    internal dict Make() => new(ImmutableList.Create<KeyValuePair<string, object?>>(_entry.AsSpan()), _index, _type);
}
