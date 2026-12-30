namespace app.module.db.code.sqlite.statement.list;

/// <summary>
/// The statements a connection keeps, each by its SQL and the list it was prepared under: the same SQL under two lists is
/// two. When there are too many, the one used longest ago goes. Its connection's to use, under the connection's lock.
/// </summary>
internal sealed class @this
{
    // How many are kept, and the longest SQL (in characters) that is.
    internal const int Most = 100;
    private const int Longest = 10_000;

    private readonly Dictionary<(string Sql, allow.@this Allow), LinkedListNode<statement.@this>> _at = new();
    // the one used last is first
    private readonly LinkedList<statement.@this> _order = new();

    /// <summary>The one kept for <paramref name="sql"/> under <paramref name="allow"/>, now the one used last; null when
    /// there is none.</summary>
    internal statement.@this? this[string sql, allow.@this allow]
    {
        get
        {
            if (!_at.TryGetValue((sql, allow), out var node)) return null;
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
        if (_at.TryGetValue((statement.Sql, statement.Allow), out var same)) Remove(same);
        else if (_at.Count == Most) Remove(_order.Last!);
        statement.IsKept = true;
        _at.Add((statement.Sql, statement.Allow), _order.AddFirst(statement));
    }

    /// <summary>Lets every one go.</summary>
    internal void Clear()
    {
        while (_order.First is { } node) Remove(node);
    }

    // One a run has now is closed when the run gives it back.
    private void Remove(LinkedListNode<statement.@this> node)
    {
        _order.Remove(node);
        _at.Remove((node.Value.Sql, node.Value.Allow));
        node.Value.IsKept = false;
        if (!node.Value.IsTaken) node.Value.Close();
    }
}
