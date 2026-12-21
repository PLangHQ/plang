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

    /// <summary>A store opens its own files: in its app's stores' folder, every verb; a path derived out of it (its
    /// parent's parent) stands as any path does.</summary>
    internal override bool Standing(global::app.type.item.path.verb verb,global::app.type.item.path.file.filesystem.@this filesystem)
        => IsUnder(filesystem.store, StringComparison.OrdinalIgnoreCase) || base.Standing(verb, filesystem);
}
