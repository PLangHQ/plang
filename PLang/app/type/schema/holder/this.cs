namespace app.type.schema.holder;

/// <summary>
/// A kept value as its characters, <paramref name="slice"/>, for what is in it to ask: its parts may say more of a field
/// than the file says at the field. Everything read from the slice has this one.
/// </summary>
internal sealed class @this(item.wire.@this slice)
{
    // Let go of once its type is known. Until then it is characters, so one row kept in memory keeps no other's value.
    private item.wire.@this? _slice = slice;

    private global::app.type.@this? _type;

    /// <summary>The type of the value, with what the parts that apply to it say. The first who asks has it read and opened;
    /// one that can't be is the error, and is asked again.</summary>
    internal async System.Threading.Tasks.ValueTask<global::app.type.@this> Type(global::app.actor.context.@this context)
    {
        // it is let go after its type is set, so whoever finds none finds the type
        if (_type == null && System.Threading.Volatile.Read(ref _slice) is { } held)
        {
            // read under the type it was written with, so nothing in it asks this one
            var value = context.App.type.list.Plang.Read(held, held.View, context).Retype(held.Type);
            System.Threading.Volatile.Write(ref _type, await new make.@this(context).Open(value));
            System.Threading.Volatile.Write(ref _slice, null);
        }
        return _type!;
    }
}
