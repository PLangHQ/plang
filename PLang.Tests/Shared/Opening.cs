namespace PLang.Tests;

/// <summary>
/// A property opened as production opens it: by its asker, through the Data it is a property of
/// (<c>new Data(key, owner.Properties[key], parent: owner)</c>), so a value read off the wire unopened (a source)
/// is read in its owner's context. A CLR leaf the bag holds as it is (a string, a number, a bool) answers as held.
/// Null when the key is absent.
/// </summary>
public static class Opening
{
    public static async System.Threading.Tasks.ValueTask<object?> Opened(this global::app.data.@this owner, string key)
    {
        var held = owner.Properties[key];
        if (held is not global::app.type.item.@this) return held;
        return await new global::app.data.@this(key, held, parent: owner).Value();
    }

    /// <summary>The property as <typeparamref name="T"/>: held as one, or converted as a CLR leaf converts.</summary>
    public static async System.Threading.Tasks.ValueTask<T?> Opened<T>(this global::app.data.@this owner, string key)
    {
        var value = await owner.Opened(key);
        if (value is null) return default;
        if (value is T typed) return typed;
        return (T)System.Convert.ChangeType(value, typeof(T));
    }
}
