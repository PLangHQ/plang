namespace app.type.rule;

/// <summary>Whether two values are the same to a schema, as <c>enum</c>, <c>const</c> and <c>uniqueItems</c> ask: letters
/// as they are written, capital and small apart, where plang's own comparison takes them as one. A number is its value
/// (1 is 1.0), and a list and a dict are what is in them.</summary>
internal sealed class same(global::app.actor.context.@this context) : IEqualityComparer<item.@this>
{
    public bool Equals(item.@this? one, item.@this? other) => (one, other) switch
    {
        (item.text.@this a, item.text.@this b) => string.Equals(a.RawText, b.RawText, System.StringComparison.Ordinal),
        (item.number.@this a, item.number.@this b) => a.Equals(b),
        (item.list.@this a, item.list.@this b) => a.CountRaw == b.CountRaw
            && a.Items(context).Zip(b.Items(context)).All(row => Equals(row.First.Peek(), row.Second.Peek())),
        (item.dict.@this a, item.dict.@this b) => a.CountRaw == b.CountRaw
            && a.Entries(context).All(entry => b.Get(entry.Name, context) is { } held && Equals(entry.Peek(), held.Peek())),
        ({ } a, { } b) => a.GetType() == b.GetType() && a.Equals(b),
        _ => one == null && other == null,
    };

    public int GetHashCode(item.@this value)
    {
        switch (value)
        {
            case item.text.@this text: return string.GetHashCode(text.RawText, System.StringComparison.Ordinal);
            case item.list.@this list:
                // over the rows' hashes with a text's keyed hash: a sender knows some of them (a date's, true's), and could
                // choose lists with one hash of any other
                int[] rows = [.. list.Items(context).Select(row => GetHashCode(row.Peek()))];
                return string.GetHashCode(System.Runtime.InteropServices.MemoryMarshal.Cast<int, char>(rows), System.StringComparison.Ordinal);
            case item.dict.@this dict:
                // the order of its names says nothing
                var entries = 0;
                foreach (var entry in dict.Entries(context))
                    entries ^= System.HashCode.Combine(System.StringComparer.OrdinalIgnoreCase.GetHashCode(entry.Name), GetHashCode(entry.Peek()));
                return entries;
            default: return value.GetHashCode();
        }
    }
}
