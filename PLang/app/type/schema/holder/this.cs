namespace app.type.schema.holder;

/// <summary>
/// A <paramref name="value"/> that was kept, for what is in it to ask: its parts may say more of a field than the file says
/// at the field. Everything taken out of the value has this one.
/// </summary>
internal sealed class @this(item.@this value)
{
    // Let go of once its type is known, so one row kept in memory doesn't keep them all.
    private item.@this? _value = value;

    private global::app.type.@this? _type;

    /// <summary>The type of the value, with what the parts that apply to it say. The first who asks has it opened; one that
    /// can't be is the error, and is asked again.</summary>
    internal async System.Threading.Tasks.ValueTask<global::app.type.@this> Type(global::app.actor.context.@this context)
    {
        // it is let go after its type is set, so whoever finds none finds the type
        if (_type == null && System.Threading.Volatile.Read(ref _value) is { } held)
        {
            System.Threading.Volatile.Write(ref _type, await new make.@this(context).Open(held));
            System.Threading.Volatile.Write(ref _value, null);
        }
        return _type!;
    }
}
