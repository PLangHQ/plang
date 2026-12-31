namespace PLang.Tests;

/// <summary>A value whose member <c>next</c> answers a new value each time it is asked, as a list's <c>random</c> does, and
/// counts how often it was: <c>%x.next%</c>.</summary>
public sealed class Counted(global::app.type.@this type, Func<object?> next) : global::app.type.item.@this(type)
{
    public int Asked { get; private set; }

    public override ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
    {
        if (!key.Equals("next", StringComparison.OrdinalIgnoreCase)) return base.Get(parent, key);
        Asked++;
        return new(new global::app.data.@this(key, next(), context: parent.Context));
    }
}
