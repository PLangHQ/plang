namespace app.module.db.code.sqlite.statement.list;

/// <summary>
/// The statements a connection keeps, each by its SQL, the list it was prepared under, and whether SQLite is to tell of the rows
/// it writes: the same SQL under two lists is two. When there are too many, the one used longest ago goes. Its connection's to
/// use, under the connection's lock.
/// </summary>
internal sealed class @this
{
    // How many are kept, and the longest SQL (in characters) that is.
    internal const int Most = 100;
    private const int Longest = 10_000;

    private readonly Dictionary<(string Sql, allow.@this Allow, bool IsTold), LinkedListNode<statement.@this>> _at = new();
    // the one used last is first
    private readonly LinkedList<statement.@this> _order = new();

    /// <summary>The one kept for <paramref name="sql"/> under <paramref name="allow"/>, of whose rows SQLite tells when
    /// <paramref name="isTold"/>, now the one used last; null when there is none.</summary>
    internal statement.@this? this[string sql, allow.@this allow, bool isTold = false]
    {
        get
        {
            if (!_at.TryGetValue((sql, allow, isTold), out var node)) return null;
            if (node != _order.First)
            {
                _order.Remove(node);
                _order.AddFirst(node);
            }
            return node.Value;
        }
    }

    /// <summary>Keeps <paramref name="statement"/>, in place of the one there is for the same.</summary>
    internal void Add(statement.@this statement)
    {
        if (statement.Sql.Length > Longest) return;
        var key = (statement.Sql, statement.Allow, statement.IsTold);
        if (_at.TryGetValue(key, out var same)) Remove(same);
        else if (_at.Count == Most) Remove(_order.Last!);
        statement.IsKept = true;
        _at.Add(key, _order.AddFirst(statement));
    }

    /// <summary>Lets every one go.</summary>
    internal void Clear()
    {
        while (_order.First is { } node) Remove(node);
    }

    // None is removed while it runs: a connection runs one at a time, and the one it runs is the one used last.
    private void Remove(LinkedListNode<statement.@this> node)
    {
        _order.Remove(node);
        _at.Remove((node.Value.Sql, node.Value.Allow, node.Value.IsTold));
        node.Value.Close();
    }
}
