using Entry = global::app.type.item.path.Entry;
using File = global::app.type.item.path.file.@this;
using Path = global::app.type.item.path.@this;

namespace app.goal.setup;

/// <summary>
/// The app's Setup: the goal <c>/Setup.goal</c> or <c>/setup/Setup.goal</c>, written in any case, whose steps run before
/// the app's own goal, each once in the app's life. Whether one has run is asked where it did its work: the database, which marks it as it saves the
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
        var key = new HashSet<string>();
        foreach (var row in (await done.Value())!.Items(context)) key.Add(await row.Peek().Letters(context));
        var run = new run.@this(this, key);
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
        var found = await In(Path.Resolve("/", context));
        if (!found.Success || await found.Value() is not File file) return found;
        return await (await file.Pr.Exists(context)).ToBooleanAsync() ? await _goals.Read(file.Pr, context)
            : context.Error(new Error($"Goal {file} isn't built; run plang build", "GoalNotBuilt", 404));
    }

    /// <summary>
    /// The file of the Setup that <paramref name="root"/>, a folder with an app in it, has: <c>Setup.goal</c> there, or in its
    /// folder <c>setup</c>; empty when it has none, and an error when it has both. The folder and the file are looked for among
    /// those there are, since they are Setup's in any case, also where the disk tells <c>Setup</c> from <c>setup</c>.
    /// </summary>
    internal async Task<data.@this> In(Path root)
    {
        var context = _app.actor.list.System.Context;
        var path = Path.Resolve("/setup/Setup.goal", context);
        var folders = await root.List("*", recursive: false, context, Entry.folder);
        if (!folders.Success || folders.Exits) return folders;
        List<Path> folder = [root, .. (await folders.Value())!.Items().Where(each => each.Name.Equals(path.Parent.Name))];

        var file = new List<File>();
        foreach (var each in folder)
        {
            var files = await each.List("*.goal", recursive: false, context);
            if (!files.Success || files.Exits) return files;
            file.AddRange((await files.Value())!.Items().Where(goal => goal.Name.Equals(path.Name)).Cast<File>());
        }
        // an app may come without its .goal files, and then its .pr says it has one
        if (file.Count == 0)
            foreach (var each in folder)
                // the app reads in its own folder with no permission, and all of it is there
                if (each.Combine("Setup.goal") is File goal && await (await goal.Pr.Exists(context)).ToBooleanAsync()) file.Add(goal);

        return file.Count switch
        {
            0 => context.Ok(),
            1 => context.Ok(file[0]),
            _ => context.Error(new Error($"The app has two setups, {file[0]} and {file[1]}, and it runs one: put the steps in one of them.", "SetupTwice", 400)),
        };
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
