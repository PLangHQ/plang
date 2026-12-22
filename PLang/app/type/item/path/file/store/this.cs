namespace app.type.item.path.file.store;

/// <summary>
/// A path in the app's stores' folder (<c>.data</c>) as plang's stores hold it: the stores' folder lands as this kind
/// (<see cref="filesystem.@this.store"/>), and every path derived from it (a child, its folder, where the OS lands for it)
/// stays this kind. <c>filesystem.store</c> is internal, so only plang's stores ever hold one; a path a step names is born a
/// plain file, which the gate leaves out of the app's folder there. Nothing about it is plang-visible.
/// </summary>
internal sealed class @this : global::app.type.item.path.file.@this
{
    /// <summary><paramref name="path"/> as the stores hold it.</summary>
    internal @this(global::app.type.item.path.file.@this path) : base(path.Absolute, path.Type)
    {
        Raw = path.Raw;
    }

    internal override global::app.type.item.path.file.@this At(string absolute, string? raw = null)
        => new @this(base.At(absolute, raw));

    /// <summary>A store opens its own files, every verb, only in its app's stores' folder: one that lands anywhere else
    /// (a link from <c>.data</c> down leads there) stands nowhere, not even in the app's own folder. Compared as the
    /// disk names it: a folder whose name differs in case is another folder where the disk counts it.</summary>
    internal override bool Standing(global::app.type.item.path.verb verb, global::app.type.item.path.file.filesystem.@this filesystem)
        => IsUnder(filesystem.store).Value;

    /// <summary>Always a store's, wherever it lands: one that doesn't stand is refused as any place in an app's stores
    /// is, with nothing to ask.</summary>
    internal override bool IsStore(global::app.type.item.path.file.filesystem.@this filesystem) => true;
}
