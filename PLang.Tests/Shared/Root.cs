namespace PLang.Tests;

/// <summary>
/// A test's own root: an app made from the code itself, not from the test process's root (<see cref="Parent"/>) — for
/// a test of what only a root does (its own code, its own store, its own wiring). Every such app in the tests is made
/// here, so how a root is born is said once.
/// </summary>
public static class Root
{
    /// <summary>A root app at <paramref name="folder"/>.</summary>
    public static global::app.@this App(string folder, string? environment = null,
        global::app.Wiring wiring = global::app.Wiring.console)
        => new(folder, environment, wiring);
}
