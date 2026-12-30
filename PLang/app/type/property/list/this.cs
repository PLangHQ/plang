using Property = global::app.type.property.@this;

namespace app.type.property.list;

/// <summary>
/// A list of properties, found by name. Whoever makes it fills it through <see cref="Add"/>: an action's class with its
/// options, the type registry with a type's members, the .pr reader and the builder with what a step set or the build
/// froze as defaults.
/// </summary>
public sealed class @this : System.Collections.Generic.IReadOnlyList<Property>
{
    private readonly System.Collections.Generic.List<Property> _rows = new();

    /// <summary>Adds a property.</summary>
    public void Add(Property property) => _rows.Add(property);

    /// <summary>Puts <paramref name="property"/> in place of the one with its name, or adds it — the
    /// builder finishing the program.</summary>
    public void Set(Property property)
    {
        var i = _rows.FindIndex(p => string.Equals(p.Name, property.Name, System.StringComparison.OrdinalIgnoreCase));
        if (i >= 0) _rows[i] = property; else _rows.Add(property);
    }

    /// <summary>Drops the rows the step didn't need to write, against the properties they fill
    /// (<paramref name="declared"/>, the catalogue's): an explicit null on an optional property, and a
    /// value equal to the property's default — its default applies, the same behaviour. A null named in
    /// <paramref name="operand"/> is a value of its own (a condition's <c>Right=null</c>) and stays.</summary>
    public async System.Threading.Tasks.ValueTask Reduce(@this declared, System.Collections.Generic.IReadOnlySet<string> operand,
        global::app.actor.context.@this context)
    {
        var dropped = new System.Collections.Generic.List<Property>();
        foreach (var row in _rows)
        {
            if (declared[row.Name] is not { } slot) continue;
            if (row.Value is null or { IsNull: true }
                    ? (slot.Nullable || slot.HasDefault) && !operand.Contains(row.Name)
                    : await slot.IsDefault(row.Value, context))
                dropped.Add(row);
        }
        _rows.RemoveAll(dropped.Contains);
    }

    /// <summary>The property named <paramref name="name"/>, or null.</summary>
    public Property? this[string name]
    {
        get
        {
            // walked, nothing made: every parameter of every run asks
            foreach (var property in _rows)
                if (string.Equals(property.Name, name, System.StringComparison.OrdinalIgnoreCase)) return property;
            return null;
        }
    }

    public Property this[int index] => _rows[index];
    public int Count => _rows.Count;
    public System.Collections.Generic.IEnumerator<Property> GetEnumerator() => _rows.GetEnumerator();
    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Writes the list as an array of property rows.</summary>
    public async System.Threading.Tasks.ValueTask Output(global::app.type.format.IWriter writer)
    {
        writer.BeginArray(Count);
        foreach (var property in _rows) await property.Output(writer);
        writer.EndArray();
    }
}
