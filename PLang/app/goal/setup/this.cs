using Entry = global::app.type.item.path.Entry;
using File = global::app.type.item.path.file.@this;
using Path = global::app.type.item.path.@this;

namespace app.goal.setup;

/// <summary>
/// The app's Setup: the goal <c>/Setup.goal</c> or <c>/setup/Setup.goal</c>, written in any case, whose steps run before
/// the app's own goal, each once in the app's life. Whether one has run is asked where it did its work: the database, which
/// marks it as it saves the work, or the app's store, which marks every other.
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

    /// <summary>The app's data sources: the program's own, and those the steps here make. An app in the folder of the app it is
    /// made from has that one's, as it has its stores; in a folder of its own it has its own.</summary>
    internal global::app.module.db.source.list.@this source
        => _source ?? System.Threading.Interlocked.CompareExchange(ref _source,
            IsShared ? ((actor.@this)_app.origin).App.goal.list.Setup.source : new(_app), null) ?? _source;
    private global::app.module.db.source.list.@this? _source;

    /// <summary>
    /// Runs what of Setup hasn't run, for <paramref name="context"/>'s actor, whose variables it leaves alone. A step that
    /// fails is the answer, and so is one that waits for an answer; the next start goes on from it.
    /// </summary>
    internal async Task<data.@this> Start(actor.context.@this context)
    {
        if (IsShared) return context.Ok();
        var found = await Goal();
        if (!found.Success || await found.Value() is not goal.@this goal) return found;

        using var child = context.Child(context.Actor, context.CancellationToken);
        var done = await source.data.Mark(child);
        if (!done.Success) return done;
        var key = new HashSet<string>();
        foreach (var row in (await done.Value())!.Items(context)) key.Add(await row.Peek().Letters(context));
        return await goal.Start(child, null, new run.@this(new keeper(this, key, child), source.data));
    }

    // Whether the app has the stores of the app it is made from, whose folder it is in: then all has run there. One that
    // runs tests ran no Setup.
    private bool IsShared => _app.origin is actor.@this { App: var maker } && maker.test?.Enabled.Value != true
        && maker.filesystem.root.Equals(_app.filesystem.root);

    // where the goal is, once it is found
    private File? _file;

    /// <summary>The goal, read from its .pr; empty when the app has none.</summary>
    internal async Task<data.@this> Goal()
    {
        var context = _app.actor.list.System.Context;
        if (_file is not { } file)
        {
            var found = await In(Path.Resolve("/", context));
            if (!found.Success || await found.Value() is not File there) return found;
            _file = file = there;
        }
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

    // Where the marks of a run of Setup are: `data` those the program's own database had as it began, a step on another data
    // source has its mark there, and the store has every other.
    private sealed class keeper(@this setup, HashSet<string> data, actor.context.@this context) : IMark
    {
        public async Task<data.@this> Has(Step step, string key)
        {
            if (data.Contains(key)) return context.Ok(true);
            var stored = await setup._app.store.Exists(Table, key);
            return !stored.Success || stored.ToBoolean() ? stored : await setup.source.IsMarked(step, key, context);
        }

        // a database's mark is enough where it can be found again: a name with a variable may say another one, or none, at the
        // next start, so the store has that step's mark too
        public Task<data.@this> Add(Step step, string key, bool isMarked)
        {
            if (isMarked && setup.source.IsFixed(step, context)) return Task.FromResult<data.@this>(context.Ok());
            var row = new Dictionary<string, object?> { ["text"] = step.Text, ["at"] = DateTimeOffset.UtcNow };
            return setup._app.store.Set(Table, key, new data.@this(key, row, context: setup._app.actor.list.System.Context));
        }
    }
}
