namespace app.module.webserver.type.header.list;

/// <summary>The headers of a message or of an answer, in their order, each name with its value; one said twice is here
/// twice. A name is the same in any case.</summary>
public sealed class @this : IReadOnlyList<KeyValuePair<string, string>>
{
    private readonly List<KeyValuePair<string, string>> _header;

    /// <summary>The headers <paramref name="header"/>, as they are now.</summary>
    public @this(IEnumerable<KeyValuePair<string, string>> header) => _header = [.. header];

    public int Count => _header.Count;

    public KeyValuePair<string, string> this[int index] => _header[index];

    /// <summary>What each header with the name <paramref name="name"/> says; empty when there is none.</summary>
    public IEnumerable<string> this[string name] => _header.Where(each => IsNamed(each, name)).Select(each => each.Value);

    /// <summary>Adds one, beside any with its name.</summary>
    internal void Add(string name, string value) => _header.Add(new(name, value));

    /// <summary>Takes away each with the name <paramref name="name"/>.</summary>
    internal void Remove(string name) => _header.RemoveAll(each => IsNamed(each, name));

    /// <summary>Takes all of them away.</summary>
    internal void Clear() => _header.Clear();

    public IEnumerator<KeyValuePair<string, string>> GetEnumerator() => _header.GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    private bool IsNamed(KeyValuePair<string, string> header, string name)
        => string.Equals(header.Key, name, System.StringComparison.OrdinalIgnoreCase);
}
