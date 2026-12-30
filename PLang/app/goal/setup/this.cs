using File = global::app.type.item.path.file.@this;

namespace app.goal.setup;

/// <summary>
/// The app's Setup: the goal <c>/Setup.goal</c> or <c>/setup/Setup.goal</c>, whose steps run before the app's own goal, each
/// once in the app's life. Whether one has run is asked where it did its work: the database, which marks it as it saves the
/// work, or the app's store, which marks every other.
/// </summary>
public sealed class @this
{
    // the store's table of what has run
    private const string Table = "setup";

    private readonly global::app.goal.list.@this _goals;
    private readonly app.@this _app;

    /// <summary>The Setup among <paramref name="goals"/>.</summary>
    public @this(global::app.goal.list.@this goals)
    {
        _goals = goals;
        _app = goals.App;
    }

    /// <summary>
    /// Runs what of Setup hasn't run, for <paramref name="context"/>'s actor, whose variables it leaves alone. A step that
    /// fails is the answer, and so is one that waits for an answer; the next start goes on from it.
    /// </summary>
    internal async Task<data.@this> Start(actor.context.@this context)
    {
        if (IsShared) return context.Ok();
        var found = await Find();
        if (!found.Success || await found.Value() is not goal.@this goal) return found;

        var done = await new global::app.module.db.source.@this(context).Setup();
        if (!done.Success) return done;
        var run = new run.@this(this, [.. (await done.Value())!.Items(context).Select(key => key.Peek().ToString()!)]);
        using var child = context.Child(context.Actor, context.CancellationToken);
        return await goal.Start(child, null, run);
    }

    // Whether the app has the stores of the app it is made from, whose folder it is in: then all has run there. One that
    // runs tests ran no Setup.
    private bool IsShared => _app.origin is actor.@this { App: var maker } && maker.test?.Enabled.Value != true
        && maker.filesystem.root.Equals(_app.filesystem.root);

    // The goal, read from its .pr; empty when the app has none.
    private async Task<data.@this> Find()
    {
        var context = _app.actor.list.System.Context;
        File[] place = [At("/Setup.goal"), At("/setup/Setup.goal")];
        var there = new List<File>();
        foreach (var source in place)
            if (await IsThere(source)) there.Add(source);
        var isBuilt = there.Count == 0;
        // an app may come without its .goal files, and then its .pr says it has one
        if (there.Count == 0)
            foreach (var source in place)
                if (await IsThere(source.Pr)) there.Add(source);

        if (there.Count == 0) return context.Ok();
        if (there.Count > 1)
            return context.Error(new Error($"The app has two setups, {there[0]} and {there[1]}, and it runs one: put the steps in one of them.", "SetupTwice", 400));
        if (!isBuilt && !await IsThere(there[0].Pr))
            return context.Error(new Error($"Goal {there[0]} isn't built; run plang build", "GoalNotBuilt", 404));
        return await _goals.Read(there[0].Pr, context);

        File At(string path) => (File)global::app.type.item.path.@this.Resolve(path, context);

        // the app reads in its own folder with no permission, and both are in it
        async Task<bool> IsThere(global::app.type.item.path.@this file) => await (await file.Exists(context)).ToBooleanAsync();
    }

    /// <summary>Whether the store has the mark of the step <paramref name="key"/> names.</summary>
    internal async Task<data.@this> IsMarked(string key) => await _app.store.Exists(Table, key);

    /// <summary>Marks <paramref name="step"/>, by <paramref name="key"/>, in the store.</summary>
    internal Task<data.@this> Mark(Step step, string key)
    {
        var context = _app.actor.list.System.Context;
        return _app.store.Set(Table, key, new data.@this(key,
            new Dictionary<string, object?> { ["text"] = step.Text, ["at"] = DateTimeOffset.UtcNow }, context: context));
    }
}
