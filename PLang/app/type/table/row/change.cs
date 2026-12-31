namespace app.type.table.row;

/// <summary>What a table keeps for a row that was changed: its values, and those it had before, each where its column
/// stands. A table that is sorted, cut or copied keeps both.</summary>
internal sealed record change(object?[] Cell, object?[] Old)
{
    /// <summary>Whether any of its values isn't what it was.</summary>
    internal bool IsChanged
    {
        get
        {
            for (var at = 0; at < Cell.Length; at++)
                if (Has(at)) return true;
            return false;
        }
    }

    /// <summary>Whether the value at <paramref name="at"/> was changed.</summary>
    internal bool Has(int at)
        => Cell[at] is byte[] bytes && Old[at] is byte[] old ? !bytes.AsSpan().SequenceEqual(old) : !Equals(Cell[at], Old[at]);
}
