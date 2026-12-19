namespace PLang.Tests;

/// <summary>
/// A command line read into the <c>app.start</c> action, run by a root at <c>/</c> as the Executor runs it by its own —
/// one that isn't testing, as the command line's root isn't: the app it starts, made and given what the line says,
/// before its goal runs.
/// </summary>
public static class Line
{
    // the root the lines run on: never disposed, it lives as long as the process
    private static readonly System.Lazy<global::app.@this> _root = new(() => Root.App("/"));

    /// <summary>The context a line runs in: the root's user, as the Executor's.</summary>
    public static global::app.actor.context.@this Context => _root.Value.actor.list.User.Context;

    /// <summary>The goal the line names — what the app it starts runs (run) or tests (testing); null when it names none.</summary>
    public static async Task<string?> Goal(string folder, string[] args)
    {
        var context = Context;
        var path = new global::app.type.item.path.file.@this(folder, context.App.type.list[typeof(global::app.type.item.path.file.@this)]);
        var start = new global::app.module.start(path, new global::app.module.line.@this(args, context), context);
        return start.Goal is null ? null : (await start.Goal.Value())?.ToString();
    }

    /// <summary>The app the line <paramref name="args"/> starts in <paramref name="folder"/>, ready to run; or the line's
    /// refusal (a line it can't read, a setting refused), the app made for it let go.</summary>
    public static async Task<(global::app.@this? App, global::app.data.@this? Error)> App(string folder, string[] args)
    {
        var context = Context;
        var path = new global::app.type.item.path.file.@this(folder, context.App.type.list[typeof(global::app.type.item.path.file.@this)]);
        global::app.module.start start;
        try { start = new global::app.module.start(path, new global::app.module.line.@this(args, context), context); }
        catch (global::app.error.AppException ex) { return (null, context.Error(ex.Error)); }
        var made = await start.App();
        return made.Success ? ((global::app.@this)(await made.Value())!, null) : (null, made);
    }
}
