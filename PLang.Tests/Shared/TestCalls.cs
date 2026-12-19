namespace PLang.Tests;

/// <summary>Settings for calls a test builds on their own: a fresh layer over a testing app's user context, with
/// <c>options</c> (the call setting's own, as a flag gives them: <c>{"history": true, "frame": {"max": 2}}</c>)
/// written through it — calls read what they capture through their context's settings.</summary>
public static class TestCalls
{
    private static readonly global::app.@this App = global::PLang.Tests.Parent.App("/tmp/plang-call-tests").Testing();

    public static System.Func<global::app.actor.setting.@this> Settings(System.Collections.Generic.IDictionary<string, object?>? options = null)
    {
        var settings = new global::app.actor.setting.@this(App.actor.list.User.Context);
        // each option at its own address (frame.max → app.call.setting.frame.max), as a flag's write keeps it
        if (options != null) Keep(settings, settings.Address(typeof(global::app.call.setting.@this)), options);
        return () => settings;
    }

    private static void Keep(global::app.actor.setting.@this settings, string address, System.Collections.Generic.IDictionary<string, object?> options)
    {
        foreach (var (key, value) in options)
            if (value is System.Collections.Generic.IDictionary<string, object?> nested) Keep(settings, $"{address}.{key}", nested);
            else settings.Set($"{address}.{key}", value);
    }

    /// <summary>A call stack of <paramref name="app"/>'s, as its context makes one: of the app's types, its settings
    /// <paramref name="settings"/>, at most <paramref name="maxDepth"/> frames deep.</summary>
    public static Calls Stack(global::app.@this app, System.Func<global::app.actor.setting.@this> settings, int maxDepth = 1500)
        => new Calls(app.type.list, settings) { MaxDepth = maxDepth };
}
