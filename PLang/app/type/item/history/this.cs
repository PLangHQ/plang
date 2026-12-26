namespace app.type.item.history;

/// <summary>
/// An item's history — the values it evolved THROUGH, newest last. A dict parsed from a file holds
/// the file; an image born from a path holds the path. A value that never narrowed has an empty
/// history. The narrowing/constructing type just <c>Add(prior)</c>s — the history owns its add.
/// Belongs to the item (<c>item.@this.history</c>).
///
/// <para>Holds the prior VALUES (not bare type entities) so slot-satisfaction reaches the actual
/// file/path — an image bound to a <c>path</c> slot answers with its path. The TYPE view is each
/// entry's <c>.Type</c> (<c>[{image},{path}]</c>). It does NOT reference the owner (the item asks its
/// own type directly) — no back-reference, so a clone never cycles into the owner graph.</para>
/// </summary>
public class @this
{
    private readonly System.Collections.Generic.List<global::app.type.item.@this> _list = new();

    /// <summary>The values this item evolved through, in order — the tail of its history (the item's
    /// own type is the head, asked separately by the item itself).</summary>
    public System.Collections.Generic.IReadOnlyList<global::app.type.item.@this> list => _list;

    /// <summary>Record that the item evolved FROM <paramref name="prior"/> — the prior's own history
    /// rides along (a source that was a file, then parsed to a dict). Idempotent by reference.</summary>
    public virtual void Add(global::app.type.item.@this? prior)
    {
        if (prior != null && !_list.Contains(prior)) _list.Add(prior);
    }

    /// <summary>Does any prior (recursively) answer to the type <paramref name="other"/>? The tail of
    /// the <c>is</c>-a check — the item asks its own type first, then defers here for the history.</summary>
    public bool Has(global::app.type.@this? other)
    {
        foreach (var p in _list)
        {
            // what was kept names only where its schema is: the value read from it has that schema, and answered already
            if (other?.IsShaped == true && IsKept(p.Type)) continue;
            if (p.Is(other)) return true;
        }
        return false;

        bool IsKept(global::app.type.@this type)
            => type.Schema is { IsAddress: true } || type.Element is { } element && IsKept(element);
    }

    /// <summary>A fact of what the item came from, read with <c>!</c> (<c>%cfg!path%</c> on the dict a read file parsed
    /// to): the newest prior first, each its own fact, else what it came from; null when none has it.</summary>
    internal async System.Threading.Tasks.ValueTask<global::app.data.@this?> Fact(string key, global::app.data.@this parent)
    {
        for (var i = _list.Count - 1; i >= 0; i--)
            if ((await _list[i].Fact(key, parent) ?? await _list[i].history.Fact(key, parent)) is { } fact) return fact;
        return null;
    }

    /// <summary>Was any prior (recursively) of the kind <paramref name="name"/>? A read <c>config.json</c> parsed to a
    /// dict still answers <c>is json</c>.</summary>
    public bool HasKind(string name)
    {
        foreach (var p in _list) if (p.IsKind(name)) return true;
        return false;
    }
}
