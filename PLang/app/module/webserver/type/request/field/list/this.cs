namespace app.module.webserver.type.request.field.list;

/// <summary>
/// The fields a visitor sent (a form's, a query's, its headers, its cookies): names and values, in the order they came. A
/// name is a name, whatever is in it: never a path into something. One sent several times holds a list of them all. One not
/// sent is empty.
/// </summary>
internal sealed class @this
{
    // the most fields one request may send: each costs far more here than the few bytes it was sent as
    private const int Most = 1024;

    private readonly global::app.type.list.@this _types;
    private readonly Dictionary<string, List<global::app.type.item.@this>> _field = new(System.StringComparer.OrdinalIgnoreCase);
    private int _count;

    /// <summary>No fields yet, their values born of <paramref name="types"/>.</summary>
    internal @this(global::app.type.list.@this types) => _types = types;

    /// <summary>Whether <paramref name="name"/> was sent.</summary>
    internal bool Has(string name) => _field.ContainsKey(name);

    /// <summary>Adds a field with the text <paramref name="value"/>, what the visitor wrote: a variable's name in it is
    /// characters.</summary>
    internal void Add(string name, string value)
        => Add(name, new global::app.type.item.text.@this(value, _types[typeof(global::app.type.item.text.@this)]));

    /// <summary>Adds a field that is a file: its bytes.</summary>
    internal void Add(string name, byte[] value)
        => Add(name, new global::app.type.item.binary.@this(value, _types[typeof(global::app.type.item.binary.@this)]));

    private void Add(string name, global::app.type.item.@this value)
    {
        if (++_count > Most)
            throw new global::app.error.AppException(new global::app.error.@this($"the request sends more than {Most} fields", "RequestUnreadable", 400));
        // plang's own mark on what it writes: no visitor's field is one
        if (string.Equals(name, "@schema", System.StringComparison.OrdinalIgnoreCase))
            throw new global::app.error.AppException(new global::app.error.@this("the request sends a field named @schema, a name plang keeps", "RequestUnreadable", 400));
        if (!_field.TryGetValue(name, out var values)) _field[name] = values = new();
        values.Add(value);
    }

    /// <summary>Them all, as the dict a step reads.</summary>
    internal global::app.type.item.dict.@this Dict()
    {
        var list = _types[typeof(global::app.type.item.list.@this)];
        var backing = new Dictionary<string, object?>(System.StringComparer.OrdinalIgnoreCase);
        foreach (var (name, values) in _field)
            backing[name] = values is [var only] ? only : new global::app.type.item.list.@this(values, list);
        return new(backing, _types[typeof(global::app.type.item.dict.@this)].Kinded("text"));
    }
}
