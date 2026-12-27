namespace app.type.schema.address;

/// <summary>The address of a schema, which a kept value's type is read as: the <paramref name="place"/> it stands at, and the
/// one it goes <paramref name="by"/> when that is another. It answers those, its <paramref name="name"/>, and a yes for
/// itself. What the file says is asked of the type it is opened to, never of this.</summary>
internal class @this(file.place.@this place, file.place.@this? by, string? name) : schema.@this(place, by, name)
{
    internal override bool IsAddress => true;

    /// <summary>The type at this address, with what the value it is in says of it too. The first who asks has it opened, and
    /// it is kept, so a value in memory has the fields it was opened with though the file changes. One that can't be opened is
    /// the error, and is asked again.</summary>
    internal override async System.Threading.Tasks.ValueTask<global::app.type.@this> Open(global::app.actor.context.@this context)
        => _opened ??= await Find(context);

    private global::app.type.@this? _opened;

    // The type the file says.
    private protected virtual System.Threading.Tasks.ValueTask<global::app.type.@this> Find(global::app.actor.context.@this context)
        => new(context.App.type.list.schema.At(Place!.Value, context));

    internal override async System.Threading.Tasks.ValueTask<global::app.type.@this> Open(item.@this item, make.@this make)
        => await make.Settled(item, await Open(make.Context));
}
