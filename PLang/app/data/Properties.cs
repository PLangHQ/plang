using System.Collections;

namespace app.data;

/// <summary>
/// Per-Data metadata key/value bag. Wire shape: a single nested
/// <c>"properties": { ... }</c> object on the canonical four-field wire shape.
///
/// <para>
/// Values must be wire-supported primitives: <c>string</c>, <c>bool</c>,
/// <c>int</c>/<c>long</c>/<c>double</c>/<c>decimal</c>, <c>DateTime</c>,
/// <c>byte[]</c>, or a nested <c>IDictionary&lt;string, object?&gt;</c> /
/// <c>IEnumerable&lt;object?&gt;</c> of the same, or an item. <c>Data</c> instances are
/// NOT allowed — Properties is the metadata channel; typed payloads ride in
/// <c>data.Value</c>. A property is opened by its asker, through the Data it belongs to.
/// </para>
///
/// <para>
/// Keys are unconstrained — any string works, including the reserved wire-
/// field names <c>name</c>/<c>type</c>/<c>value</c>/<c>signature</c>/<c>properties</c>,
/// because Properties live inside their own JSON object on the wire and can
/// never collide with the top-level reserved fields.
/// </para>
///
/// <para>
/// Navigation: <c>%x.field%</c> reads <c>data.Value</c>'s structural shape;
/// <c>%x!key%</c> reads <c>data.Properties[key]</c>. The two namespaces are
/// disjoint — <c>%user.kind%</c> and <c>%user!kind%</c> can coexist with
/// different values.
/// </para>
/// </summary>
public sealed class Properties : IEnumerable<KeyValuePair<string, object?>>
{
    private readonly Dictionary<string, object?> _items = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The value at <paramref name="key"/> as held — an item read off the wire may be unopened (a source), so
    /// its asker opens it through the Data it is a property of: <c>new Data(key, owner.Properties[key], parent: owner)</c>.
    /// Null when the key is absent.</summary>
    public object? this[string key]
    {
        get => _items.TryGetValue(key, out var value) ? value : null;
        set
        {
            EnsureSupportedValue(value);
            if (value == null) _items.Remove(key);
            else _items[key] = value;
        }
    }

    public void Add(string key, object? value)
    {
        EnsureSupportedValue(value);
        _items.Add(key, value);
    }

    /// <summary>Reads the bag off the reader — its own <c>"properties": {…}</c> object. Values are
    /// read as they come: a scalar as it is; a value written as its own layer (<c>@schema</c> first, its type
    /// named) as its item, opened by its asker; any other object or array as a dict or a list. A signed layer
    /// refuses the whole read.</summary>
    public static Properties Read(ref global::app.type.item.kind.json.Reader reader, global::app.type.reader.ReadContext ctx)
    {
        var props = new Properties();
        if (reader.Null()) return props;
        reader.BeginObject();
        while (reader.NextName(out var key))
        {
            // a value written as its own layer names its schema first (a dict never holds that key: '@schema' is
            // reserved), and reads back as itself, through its type; any other object is a dict, as written
            if (reader.Peek() == global::app.type.format.TokenKind.Object)
            {
                var probe = reader;
                if (probe.NextName(out var first) && first == global::app.data.@this.WireSchema)
                {
                    // the layer as the schema table names it, in whatever case it is written: a property holds a value,
                    // so only a data layer is one; any other (a signed one) is no write's — the setter refuses a Data —
                    // and spliced in it refuses the whole Data, never a property read as if it were plain
                    var layer = global::app.data.schema.@this.Instance.Reader(probe.String());
                    if (layer.Schema != global::app.data.@this.WireSchemaData)
                        throw new global::app.error.DeclinedException(new global::app.error.@this(
                            $"property '{key}' is a {layer.Schema} layer: a property holds a value, never a {layer.Schema}",
                            "PropertyInvalid", 400));
                    // held as the item it was written as, opened by its asker through the Data it is a property of
                    props._items[key] = layer.Read(ref reader, ctx).Peek();
                    continue;
                }
            }
            props[key] = reader.Peek() switch
            {
                global::app.type.format.TokenKind.Null => null,
                global::app.type.format.TokenKind.Bool => reader.Bool(),
                // a number by number's one rule (an integer long, or biginteger past it; a decimal point
                // double), held as the raw CLR scalar the bag holds, as it holds a bool or a string
                global::app.type.format.TokenKind.Number => ((global::app.type.item.number.@this)reader.Number()).BoxedValue,
                global::app.type.format.TokenKind.String => reader.String(),
                global::app.type.format.TokenKind.Object => ctx.View.Reader(ctx.Context.App.type.list["dict"], null, ctx.Context).Read(ref reader, null, ctx),
                _ => ctx.View.Reader(ctx.Context.App.type.list["list"], null, ctx.Context).Read(ref reader, null, ctx),
            };
        }
        reader.EndObject();
        return props;
    }

    public bool Remove(string key) => _items.Remove(key);
    public bool ContainsKey(string key) => _items.ContainsKey(key);
    public bool Contains(string key) => _items.ContainsKey(key);

    /// <summary>
    /// Sets a property value. Equivalent to <c>this[name] = value</c> — the verb form
    /// (e.g. <c>result.Properties.Set("branchIndex", 0)</c>).
    /// </summary>
    public void Set(string name, object? value) => this[name] = value;

    public void Clear() => _items.Clear();

    public int Count => _items.Count;

    public IEnumerator<KeyValuePair<string, object?>> GetEnumerator() => _items.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => _items.GetEnumerator();

    public Properties Clone()
    {
        var clone = new Properties();
        foreach (var kvp in _items) clone._items[kvp.Key] = kvp.Value;
        return clone;
    }

    // A top-level gate: a Data never enters the bag (a property holds a value; the read refuses any layer but a
    // value's for the same reason); a CLR scalar, an item or a raw collection does. A collection is taken without
    // walking its members: a member the writer can't write refuses at the write, naming its type.
    private static void EnsureSupportedValue(object? value)
    {
        if (value is null) return;
        if (value is global::app.data.@this)
            throw new ArgumentException(
                "Property values must be wire-supported primitives. Data instances belong in data.Value, not Properties.",
                nameof(value));
        if (value is string or bool or int or long or double or decimal or float
            or DateTime or DateTimeOffset or byte[] or Guid) return;
        // every value is an item — a final leaf writes as its token, any other as its own layer
        if (value is global::app.type.item.@this) return;
        // Raw infra collections (a C#-composed IDictionary/IEnumerable) ride
        // structurally — the native dict/list are already covered by `item` above.
        if (value is System.Collections.IDictionary or System.Collections.IEnumerable) return;
        throw new ArgumentException(
            $"Property value of type {value.GetType()} is not a wire-supported primitive.",
            nameof(value));
    }
}
