namespace PLang.Tests;

/// <summary>
/// A test's own root: an app made from the code itself, not from the test process's root (<see cref="Parent"/>) — for
/// a test of what only a root does (its own code, its own store, its own wiring). Every such app in the tests is made
/// here, so how a root is born is said once: its folder a path, its stores in the folder's <c>.data</c>.
/// </summary>
public static class Root
{
    /// <summary>A root app at <paramref name="folder"/>, its actors wired as <paramref name="wiring"/> says, born in the
    /// run <paramref name="mode"/> (as a command line says it).</summary>
    public static global::app.@this App(string folder, global::app.Wiring wiring = global::app.Wiring.console, global::app.Mode mode = global::app.Mode.Run)
    {
        var path = Folder(folder);
        return new(path, Code(wiring, folder, mode));
    }

    /// <summary>The code a root at <paramref name="folder"/> is made from, its stores in the folder's <c>.data</c> — for a
    /// test of the code's own facts (its types), with no app made.</summary>
    internal static global::app.origin.code Code(global::app.Wiring wiring = global::app.Wiring.none, string folder = "/", global::app.Mode mode = global::app.Mode.Run)
        => new(wiring, Folder(folder).Combine(global::app.store.@this.Folder), mode);

    // the folder a root is at, a path once here
    private static global::app.type.item.path.file.@this Folder(string folder)
        => new(folder, new global::app.type.@this("path", typeof(global::app.type.item.path.file.@this), "file"));

    /// <summary>A sub app at <paramref name="folder"/>, made by <paramref name="maker"/>: in its app's folder or under it.</summary>
    public static global::app.@this Sub(this global::app.actor.@this maker, string folder)
        => new(new global::app.type.item.path.file.@this(folder, maker.App.type.list[typeof(global::app.type.item.path.file.@this)]), maker);
}
