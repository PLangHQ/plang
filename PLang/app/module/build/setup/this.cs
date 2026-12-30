using File = app.type.item.path.file.@this;
using Goal = app.goal.@this;
using Path = app.type.item.path.@this;

namespace app.module.build.setup;

/// <summary>
/// The Setups of the goals a build builds. A goal belongs to the nearest one up from its own folder, so that small apps in
/// folders of their own are built together, each on its own tables. It is the one this build builds, as far as its steps have
/// got, or else what its last build saved.
/// </summary>
internal sealed class @this
{
    // each Setup, by where it is written; and what each folder has: a goal, nothing, or what stops it
    private readonly Dictionary<Path, Goal> _goal = [];
    private readonly Dictionary<Path, data.@this> _folder = [];

    /// <summary>Whether <paramref name="file"/> is a Setup's: any folder may have one.</summary>
    internal bool Is(Path file) => file.Name.ToString().Equals("Setup.goal", StringComparison.OrdinalIgnoreCase);

    /// <summary>The folder whose app <paramref name="file"/>, a Setup's, is for: its own, or the one its folder <c>setup</c> is
    /// in.</summary>
    internal Path Folder(Path file)
        => file.Parent.Name.ToString().Equals("setup", StringComparison.OrdinalIgnoreCase) ? file.Parent.Parent : file.Parent;

    /// <summary>This build builds <paramref name="goal"/>, a Setup.</summary>
    internal void Add(Goal goal)
    {
        _goal[goal.Path!] = goal;
        _folder.Clear();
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
        if (_goal.TryGetValue(file, out var goal)) return context.Ok(goal);
        var saved = await file.Pr.Read(context);
        return saved.Success && await saved.Value() is Goal ? saved
            : context.Error(new Error($"The tables are made by {file}, which isn't built. Build it, and then the goals that use them.", "SetupNotBuilt", 404));
    }

    /// <summary>The steps of <paramref name="saved"/>, what the last build saved, that <paramref name="goal"/>, the same Setup as
    /// it is written now, hasn't got: each was changed or taken out. One that has only moved is there.</summary>
    internal IEnumerable<Error> Gone(Goal goal, Goal saved)
    {
        var text = goal.Step.Items().Select(step => step.Text).ToList();
        foreach (var step in Every(saved.Step))
            if (step.Code.Count > 0 && !text.Remove(step.Text))
                yield return new Error($"\"{step.Text}\" in {goal.Path} is changed or taken out since it was built. Where it has run, what it did stays: "
                    + "write what is to change as a new step.", "SetupChanged", 409);
    }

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
