namespace app.data;

/// <summary>
/// What a variable's value carries with it — its properties (<c>!</c>) and the properties a program added to it (<c>.</c>).
/// A face of the same variable (a typed view) shares it; a copy (a new variable over the same value) takes its own,
/// the bag and the list copied, what they hold shared. What travels with a value is added here, once.
/// </summary>
internal sealed class attachment
{
    /// <summary>The value's properties — made the first time they are asked for; the first made is the one kept.</summary>
    public Properties Properties
    {
        get => System.Threading.LazyInitializer.EnsureInitialized(ref _properties, static () => new());
        set => _properties = value;
    }
    private Properties? _properties;

    /// <summary>Whether the value carries any property — asked without making the bag.</summary>
    public bool HasProperties => _properties is { Count: > 0 };

    /// <summary>The properties a program added — made, holding <paramref name="type"/>, the first time they are asked
    /// for; the first made is the one kept.</summary>
    public global::app.type.item.property.list.@this Property(global::app.type.@this type)
        => _property ?? System.Threading.Interlocked.CompareExchange(ref _property, new(type), null) ?? _property;
    private global::app.type.item.property.list.@this? _property;

    /// <summary>Whether a program added any property — asked without making the list.</summary>
    public bool HasProperty => _property?.IsTruthy() == true;

    /// <summary>Nothing carried yet.</summary>
    public attachment() { }

    /// <summary>What a value carries as it was read or copied: its properties and what a program added to it.</summary>
    public attachment(Properties? properties, global::app.type.item.property.list.@this? property)
    {
        _properties = properties;
        _property = property;
    }

    /// <summary>A copy for a new variable over the same value; none when it carries nothing (most values), so the copy
    /// starts with nothing too.</summary>
    public attachment? Copy() => HasProperties || HasProperty ? new(_properties?.Clone(), _property?.Copy()) : null;
}
