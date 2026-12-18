namespace PLang.Tests;

/// <summary>
/// The test process's root: the one app every test's app is made from, as the CLI's app is its process's
/// (<c>new global::app.@this(path, global::PLang.Tests.Parent.Actor)</c>). A test's app takes from it what's the same for
/// every app made from the same code — the code's facts — and makes the rest itself. A test session is open on it, so
/// its store is in memory, and so is every app's made from it; its identity is a real one, made once for
/// the process, so a test's app that signs with real crypto signs as a real key (one on the no-crypto mock ignores
/// it). Never disposed: it lives as long as the process. Its folder is the disk's root, so a test's app may be made
/// at any folder: a sub app is made in its maker's folder or under it.
/// </summary>
public static class Parent
{
    private static readonly System.Lazy<global::app.@this> _app = new(() =>
    {
        var app = new global::app.@this("/");
        app.test.list.Open(app.actor.list.User);
        return app;
    });

    /// <summary>The actor every test's app is made by: the process parent's user.</summary>
    public static global::app.actor.@this Actor => _app.Value.actor.list.User;

    /// <summary>A test's app at <paramref name="folder"/>, made by the process parent's user.</summary>
    public static global::app.@this App(string folder) => new(folder, Actor);
}
