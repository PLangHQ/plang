using Goal = global::app.goal.@this;
using StatInfo = global::app.type.item.path.@this.StatInfo;

namespace app.module.webserver.type.setup.goal.file;

/// <summary>A goal that ran, by its file: it is another when the app loads another one from it, and one that can't be read is
/// another when its <c>.pr</c> is.</summary>
internal sealed class @this : goal.@this
{
    private readonly global::app.type.item.path.@this _path;
    private readonly global::app.goal.list.@this _goals;

    // what the file held; null when it couldn't be read, and then what its .pr was
    private Goal? _goal;
    private StatInfo? _pr;

    /// <summary><paramref name="goal"/>, the first of its file, one of <paramref name="goals"/>.</summary>
    internal @this(Goal goal, global::app.goal.list.@this goals) => (_path, _goal, _goals) = (goal.Path!, goal, goals);

    internal override async System.Threading.Tasks.Task<bool> IsChanged()
    {
        var context = _goals.App.actor.list.System.Context;
        // before it is read: one written meanwhile is another when it is next asked about
        var pr = _path is global::app.type.item.path.file.@this file ? await (await file.Pr.Stat(context)).Value() as StatInfo : null;
        var loaded = await _goals.Load(_path);
        var goal = loaded.Success ? loaded.Peek() as Goal : null;
        var isChanged = goal != null || _goal != null ? !ReferenceEquals(goal, _goal) : pr == null || _pr == null ? pr != _pr : !pr.Same(_pr);
        (_goal, _pr, Unread) = (goal, pr, goal == null ? loaded.Error : null);
        return isChanged;
    }

    public override bool Equals(object? obj) => obj is @this other && _path.Equals(other._path);

    public override int GetHashCode() => _path.GetHashCode();
}
