namespace app.type.schema.address.value;

/// <summary>The <paramref name="address"/> of a kept value's own schema, with the value as its characters,
/// <paramref name="slice"/>: the parts that apply to it may say more of a field than the file says at the field. Everything
/// read from the slice asks this one.</summary>
internal sealed class @this(schema.@this address, item.wire.@this slice)
    : schema.address.@this(address.Place!.Value, address.By, address.Name)
{
    // Let go of once its type is known. Until then it is characters, so one row kept in memory keeps no other's value.
    private item.wire.@this? _slice = slice;

    private global::app.type.@this? _type;

    /// <summary>The type of the value, with what the parts that apply to it say. The first who asks has it read and opened;
    /// one that can't be is the error, and is asked again.</summary>
    internal override async System.Threading.Tasks.ValueTask<global::app.type.@this> Open(global::app.actor.context.@this context)
    {
        // it is let go after its type is set, so whoever finds none finds the type
        if (_type == null && System.Threading.Volatile.Read(ref _slice) is { } slice)
        {
            // read under the type it was written with, so nothing in it asks this one
            var value = context.App.type.list.Plang.Read(slice, slice.View, context).Retype(slice.Type);
            System.Threading.Volatile.Write(ref _type, await new make.@this(context).Open(value));
            System.Threading.Volatile.Write(ref _slice, null);
        }
        return _type!;
    }

    // its parts are settled already
    internal override System.Threading.Tasks.ValueTask<global::app.type.@this> Open(item.@this item, make.@this make) => Open(make.Context);
}
