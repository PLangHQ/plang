using File = app.type.item.path.file.@this;
using Goal = app.goal.@this;
using Goals = app.module.build.goal.list.@this;
using Path = app.type.item.path.@this;
using Sources = app.module.db.source.list.build.@this;

namespace app.module.build.setup;

/// <summary>
/// The Setups of the goals a build builds. A goal belongs to the nearest one up from its own folder, so that small apps in
/// folders of their own are built together, each on its own tables. It is the one this build builds, as far as its steps have
/// got, or else what its last build saved. The goals its data sources name are found the same way.
/// </summary>
internal sealed class @this
{
    // every goal this build builds, by its address; what each folder has: a Setup, nothing, or what stops it; and the data
    // sources of each Setup, and of each goal that has none
    private readonly Dictionary<string, Goal> _goal = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<Path, data.@this> _folder = [];
    private readonly Dictionary<Goal, Sources> _source = new(ReferenceEqualityComparer.Instance);

    /// <summary>Whether <paramref name="file"/> is a Setup's: any folder may have one.</summary>
    internal bool Is(Path file) => file.Name.ToString().Equals("Setup.goal", StringComparison.OrdinalIgnoreCase);

    /// <summary>The folder whose app <paramref name="file"/>, a Setup's, is for: its own, or the one its folder <c>setup</c> is
    /// in.</summary>
    internal Path Folder(Path file)
        => file.Parent.Name.ToString().Equals("setup", StringComparison.OrdinalIgnoreCase) ? file.Parent.Parent : file.Parent;

    /// <summary>This build builds <paramref name="goal"/>, and those under it in its file.</summary>
    internal void Add(Goal goal)
    {
        _goal[goal.Address!] = goal;
        foreach (var child in goal.Child.Items()) Add(child);
        _folder.Clear();
        _source.Clear();
    }

    // Those another file's goal can name: each file's own goal, and none of the ones under it.
    private IEnumerable<Goal> Top => _goal.Values.Where(goal => goal.Parent == null);

    /// <summary><paramref name="goal"/> as this build has it, its steps as far as they have got: a step that was built before is
    /// one of the goal its <c>.pr</c> holds. Itself when this build doesn't build it.</summary>
    internal Goal Built(Goal goal) => goal.Address is { } address && _goal.TryGetValue(address, out var built) ? built : goal;

    /// <summary>The data sources of the app that <paramref name="goal"/>, one of <paramref name="app"/>'s, is in, as its Setup
    /// says them.</summary>
    internal async ValueTask<Sources> Source(Goal goal, app.@this app)
    {
        var found = await Of(goal, app.actor.list.System.Context);
        var setup = found.Success ? await found.Value() as Goal : null;
        // with no Setup, why is told of the goal, so the list is its own
        return _source.TryGetValue(setup ?? goal, out var source) ? source : _source[setup ?? goal] = new(app, this, setup, found.Error);
    }

    /// <summary>The goal <paramref name="name"/> that a step of <paramref name="setup"/>, of <paramref name="app"/>, names, found
    /// as the run finds it: one this build builds, else as its last build saved it.</summary>
    internal async Task<data.@this> Find(string name, Goal setup, app.@this app)
    {
        var goals = app.goal.list;
        var context = app.actor.list.System.Context;
        if (goals.Find(name, setup, Top) is { } goal) return context.Ok(Built(goal));
        var found = await goals.Find(name, setup);
        return found.Success && await found.Value() is { Address: null }
            ? context.Error(new Error($"'{name}' names no goal of its own, and a setup goal is one.", "GoalNotFound", 404)) : found;
    }

    /// <summary>The Setup <paramref name="goal"/> belongs to, itself when it is one. An error when there is none, when it isn't
    /// built, and when its folder has two.</summary>
    internal async Task<data.@this> Of(Goal goal, actor.context.@this context)
    {
        var root = Path.Resolve("/", context);
        for (var folder = goal.Folder ?? root; ; folder = folder.Parent)
        {
            if (!_folder.TryGetValue(folder, out var found)) found = _folder[folder] = await In(folder, context);
            if (!found.Success || await found.Value() is Goal) return found;
            // the root is the last, and so is the top of a goal's own path when it lies elsewhere
            if (folder.Equals(root) || folder.Parent.Equals(folder))
                return context.Error(new Error($"{goal.Path} uses the database, and there is no Setup that makes its tables. Write /Setup.goal, with a step for each: "
                    + "create table users, columns: name(text), email(text, unique).", "SetupNotBuilt", 404));
        }
    }

    // The Setup `folder` has; empty when it has none.
    private async Task<data.@this> In(Path folder, actor.context.@this context)
    {
        var found = await context.App.goal.list.Setup.In(folder);
        if (!found.Success || await found.Value() is not File file) return found;
        if (Top.FirstOrDefault(each => file.Equals(each.Path)) is { } goal) return context.Ok(goal);
        var saved = await file.Pr.Read(context);
        return saved.Success && await saved.Value() is Goal ? saved
            : context.Error(new Error($"The tables are made by {file}, which isn't built. Build it, and then the goals that use them.", "SetupNotBuilt", 404));
    }

    /// <summary><paramref name="goals"/>, those this build builds, in the order it builds them.</summary>
    internal async Task<Goals> Order(List<Goal> goals, app.@this app)
    {
        var setups = new List<Goal>();
        foreach (var goal in goals)
            if (await Of(goal, app.actor.list.System.Context) is { Success: true } found && await found.Value() is Goal setup && !setups.Exists(each => ReferenceEquals(each, setup)))
                setups.Add(setup);
        return new(goals, setups, this, app.type.list[typeof(global::app.type.item.list.@this<Goal>)]);
    }

    /// <summary>The goals this build builds that the data sources of <paramref name="setup"/>, of <paramref name="app"/>, name as
    /// their setup goals, in their order, as far as its steps have code.</summary>
    internal IEnumerable<Goal> Named(Goal setup, app.@this app)
    {
        foreach (var action in setup.Step.Items().SelectMany(step => step.Always))
            if (IsSource(action) && action[nameof(db.Source.Setup)]?.Value?.RawText is { } name
                && app.goal.list.Find(name, setup, Top) is { } goal)
                yield return goal;
    }

    /// <summary>The steps of <paramref name="saved"/>, what the last build saved, that <paramref name="goal"/>, the same Setup as
    /// it is written now, hasn't got: each was changed or taken out. One that has only moved is there.</summary>
    internal IEnumerable<Error> Gone(Goal goal, Goal saved)
    {
        var text = goal.Step.Items().Select(step => step.Text).ToList();
        foreach (var step in Every(saved.Step))
            if (step.Code.Count > 0 && !text.Remove(step.Text))
                yield return new Error($"\"{step.Text}\" in {goal.Path} is changed or taken out since it was built. "
                    + (step.Code.Every.Any(IsSource)
                        ? "From the next start its data source is as the step says now, and the databases it had stay where they are. One whose step is gone, or has another name now, stays as it was."
                        : "Where it has run, what it did stays: write what is to change as a new step."), "SetupChanged", 409);
    }

    private bool IsSource(global::app.goal.step.action.@this action) => action.Module.Handler(action.Name) == typeof(db.Source);

    // The steps, with the ones indented under each, as the source has them.
    private IEnumerable<Step> Every(global::app.goal.step.list.@this steps)
    {
        foreach (var step in steps.Items())
        {
            yield return step;
            foreach (var under in step.Code.Items().SelectMany(action => Every(action.Child)))
                if (under.Line.Number != step.Line.Number) yield return under;
        }
    }
}
